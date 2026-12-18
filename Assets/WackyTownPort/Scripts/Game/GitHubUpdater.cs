using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
// Only the Windows standalone player and the Editor have this updater. The Android build leaves it out, and FrontEnd.cs
// guards its calls the same way.
namespace WackyTown.Game
{
    // Checks GitHub Releases once on standalone Windows startup and, when a newer release exists and the player clicks
    // "Update vX.Y.Z", downloads the release archive into %TEMP%, fails closed unless SHA-256 matches, verifies and
    // extracts off the main thread, launches a detached PowerShell updater targeting the exact game folder, and relaunches.
    public sealed class GitHubUpdater : IDisposable
    {
        public const string Owner = "jaserand-1985";
        public const string Repo = "WackyTownUnity";
        public const string LatestReleaseUrl = "https://api.github.com/repos/" + Owner + "/" + Repo + "/releases/latest";

        public sealed class ReleaseInfo
        {
            public string Tag, HtmlUrl, AssetName, DownloadUrl, ExpectedSha256, Sha256Url;
            public Version Version;
            public long AssetSize;
        }

        [Serializable]
        sealed class GitHubAsset
        {
            public string name;
            public string browser_download_url;
            public string digest;
            public long size;
        }

        [Serializable]
        sealed class GitHubRelease
        {
            public string tag_name;
            public string html_url;
            public bool draft;
            public bool prerelease;
            public GitHubAsset[] assets;
        }

        enum State { Idle, Checking, Available, DownloadingZip, DownloadingHash, Preparing, Applying, Failed }

        State state;
        ReleaseInfo available;
        UnityWebRequestAsyncOperation op;
        Task<(bool ok, string label, string detail, string stageDir)> prepTask;
        string workDir, zipPath;
        int lastPct = -1;

        public Action<string, bool> OnUiChanged;

        public static string ResolveInstallDirectory(string dataPath)
        {
            if (string.IsNullOrWhiteSpace(dataPath)) return null;
            string trimmed = dataPath.TrimEnd('\\', '/');
            if (string.IsNullOrEmpty(trimmed)) return null;
            return Path.GetDirectoryName(trimmed);
        }

        public static bool ValidateInstallTarget(string installDir, string exeName)
        {
            if (string.IsNullOrWhiteSpace(installDir) || string.IsNullOrWhiteSpace(exeName)) return false;
            string trimmed = installDir.TrimEnd('\\', '/');
            if (string.IsNullOrEmpty(trimmed) || string.IsNullOrEmpty(Path.GetDirectoryName(trimmed))) return false;
            if (!Directory.Exists(trimmed)) return false;
            return File.Exists(Path.Combine(trimmed, exeName)) &&
                   Directory.Exists(Path.Combine(trimmed, "WackyTown_Data"));
        }

        public static bool ParseVersion(string raw, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash >= 0) s = s.Substring(0, dash);
            int plus = s.IndexOf('+');
            if (plus >= 0) s = s.Substring(0, plus);
            string[] parts = s.Split('.');
            if (parts.Length == 2) s += ".0";
            if (!Version.TryParse(s, out Version parsed)) return false;
            version = new Version(parsed.Major, Math.Max(0, parsed.Minor), Math.Max(0, parsed.Build));
            return true;
        }

        public static bool IsNewer(string candidateTag, string currentVersion)
        {
            return ParseVersion(candidateTag, out Version next) &&
                   ParseVersion(currentVersion, out Version current) &&
                   next > current;
        }

        public static ReleaseInfo ParseRelease(string json, string currentVersion)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            GitHubRelease rel = JsonUtility.FromJson<GitHubRelease>(json);
            if (rel == null || rel.draft || rel.prerelease) return null;
            if (!IsNewer(rel.tag_name, currentVersion) || !ParseVersion(rel.tag_name, out Version ver)) return null;
            if (rel.assets == null || rel.assets.Length == 0) return null;

            GitHubAsset zipAsset = null;
            foreach (GitHubAsset a in rel.assets)
            {
                if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                if (string.Equals(a.name, "WackyTown-win-x64.zip", StringComparison.OrdinalIgnoreCase)) { zipAsset = a; break; }
            }
            if (zipAsset == null)
            {
                foreach (GitHubAsset a in rel.assets)
                {
                    if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                    if (a.name.IndexOf("win", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { zipAsset = a; break; }
                }
            }
            if (zipAsset == null)
            {
                foreach (GitHubAsset a in rel.assets)
                {
                    if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                    if (a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { zipAsset = a; break; }
                }
            }
            if (zipAsset == null) return null;

            string expectedHash = ExtractSha256Token(zipAsset.digest);
            string hashUrl = null;
            foreach (GitHubAsset a in rel.assets)
            {
                if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                if (string.Equals(a.name, zipAsset.name + ".sha256", StringComparison.OrdinalIgnoreCase) ||
                    a.name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase))
                {
                    hashUrl = a.browser_download_url;
                    break;
                }
            }
            if (string.IsNullOrEmpty(expectedHash) && string.IsNullOrEmpty(hashUrl)) return null;

            return new ReleaseInfo
            {
                Tag = rel.tag_name,
                Version = ver,
                HtmlUrl = string.IsNullOrEmpty(rel.html_url)
                    ? "https://github.com/" + Owner + "/" + Repo + "/releases/latest"
                    : rel.html_url,
                AssetName = zipAsset.name,
                DownloadUrl = zipAsset.browser_download_url,
                AssetSize = zipAsset.size,
                ExpectedSha256 = expectedHash,
                Sha256Url = hashUrl
            };
        }

        public static bool TryApplyChecksumText(ReleaseInfo info, string rawChecksumText)
        {
            if (info == null) return false;
            string token = ExtractSha256Token(rawChecksumText);
            if (string.IsNullOrEmpty(token)) return false;
            info.ExpectedSha256 = token;
            return true;
        }

        public static string ExtractSha256Token(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string s = text.Trim();
            if (s.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            string[] tokens = s.Split(new[] { ' ', '\t', '\r', '\n', '*' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) return null;
            string hex = tokens[0].Trim();
            if (hex.Length != 64) return null;
            for (int i = 0; i < hex.Length; i++)
            {
                char c = hex[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!ok) return null;
            }
            return hex.ToLowerInvariant();
        }

        public static bool VerifySha256(string filePath, string expectedHex)
        {
            string want = ExtractSha256Token(expectedHex);
            if (string.IsNullOrEmpty(want) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return false;
            using (var sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(filePath))
            {
                byte[] bytes = sha.ComputeHash(fs);
                var sb = new StringBuilder(64);
                for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
                return string.Equals(sb.ToString(), want, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string FindExtractedAppRoot(string extractDir)
        {
            if (string.IsNullOrEmpty(extractDir) || !Directory.Exists(extractDir)) return null;
            if (File.Exists(Path.Combine(extractDir, "WackyTown.exe")) &&
                Directory.Exists(Path.Combine(extractDir, "WackyTown_Data")))
                return extractDir;
            foreach (string exe in Directory.GetFiles(extractDir, "WackyTown.exe", SearchOption.AllDirectories))
            {
                string dir = Path.GetDirectoryName(exe);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(Path.Combine(dir, "WackyTown_Data")))
                    return dir;
            }
            return null;
        }

        public static string BuildApplyScript(int waitPid, string stageDir, string installDir, string exeName, bool relaunch = true)
        {
            string Esc(string v) => (v ?? "").Replace("'", "''");
            var lines = new System.Collections.Generic.List<string>
            {
                "$ErrorActionPreference = 'Stop'",
                $"$waitPid = {waitPid}",
                $"$stage = '{Esc(stageDir)}'",
                $"$dest = '{Esc(installDir)}'",
                $"$exeName = '{Esc(exeName)}'",
                "$exe = Join-Path $dest $exeName",
                "if (-not (Split-Path -Parent ($dest.TrimEnd('\\', '/')))) { throw 'Refusing to mirror into a drive root.' }",
                "if (-not (Test-Path (Join-Path $stage $exeName)) -or -not (Test-Path (Join-Path $stage 'WackyTown_Data'))) { throw 'Staged update is missing game files.' }",
                "if (-not (Test-Path (Join-Path $dest $exeName)) -or -not (Test-Path (Join-Path $dest 'WackyTown_Data'))) { throw 'Destination is not an existing WackyTown install folder.' }",
                "for ($i = 0; $i -lt 120; $i++) {",
                "  if ($waitPid -le 0 -or -not (Get-Process -Id $waitPid -ErrorAction SilentlyContinue)) { break }",
                "  Start-Sleep -Milliseconds 250",
                "}",
                "robocopy $stage $dest /MIR /R:8 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null",
                "if ($LASTEXITCODE -ge 8) { throw \"robocopy failed with exit code $LASTEXITCODE\" }"
            };
            if (relaunch) lines.Add("Start-Process -FilePath $exe -WorkingDirectory $dest");
            lines.Add("$workRoot = Split-Path -Parent $stage");
            lines.Add("if ($workRoot -and (Test-Path $workRoot)) {");
            lines.Add("  Start-Sleep -Milliseconds 500");
            lines.Add("  Remove-Item -Path $workRoot -Recurse -Force -ErrorAction SilentlyContinue");
            lines.Add("}");
            return string.Join("\r\n", lines);
        }

        public void StartCheck(bool skip)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (skip || Application.isEditor || state != State.Idle) return;
            UnityWebRequest req = BuildGet(LatestReleaseUrl);
            req.timeout = 10;
            op = req.SendWebRequest();
            state = State.Checking;
#endif
        }

        public void BeginUpdate()
        {
            if (state != State.Available || available == null) return;
            string exeName = CurrentExeName();
            string installDir = ResolveInstallDirectory(Application.dataPath);
            if (!ValidateInstallTarget(installDir, exeName))
            {
                Fail("Invalid Install", "Install folder validation failed for dataPath: " + Application.dataPath);
                return;
            }
            if (!CanWriteToDirectory(installDir))
            {
                Application.OpenURL(available.HtmlUrl);
                Notify("Opened Release", false);
                return;
            }
            string root = Path.Combine(Path.GetTempPath(), "WackyTownUpdate");
            workDir = Path.Combine(root, "v" + available.Version + "_" + Guid.NewGuid().ToString("N").Substring(0, 6));
            Directory.CreateDirectory(workDir);
            zipPath = Path.Combine(workDir, available.AssetName);

            UnityWebRequest req = BuildGet(available.DownloadUrl);
            var handler = new DownloadHandlerFile(zipPath) { removeFileOnAbort = true };
            req.downloadHandler = handler;
            req.timeout = 600;
            op = req.SendWebRequest();
            lastPct = -1;
            state = State.DownloadingZip;
            Notify("Downloading 0%", false);
        }

        public void Poll()
        {
            if (state == State.Preparing && prepTask != null)
            {
                if (!prepTask.IsCompleted) return;
                Task<(bool ok, string label, string detail, string stageDir)> finished = prepTask;
                prepTask = null;
                if (finished.IsFaulted)
                {
                    Fail("Update Failed", finished.Exception?.GetBaseException().Message ?? "Background preparation error.");
                    return;
                }
                var res = finished.Result;
                if (!res.ok)
                {
                    Fail(res.label, res.detail);
                    return;
                }
                LaunchApplyAndQuit(res.stageDir);
                return;
            }
            if (op == null) return;
            if (state == State.Checking)
            {
                if (!op.isDone) return;
                UnityWebRequest req = op.webRequest;
                string body = req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null;
                req.Dispose();
                op = null;
                ReleaseInfo parsed = ParseRelease(body, Application.version);
                if (parsed == null) { state = State.Idle; return; }
                available = parsed;
                state = State.Available;
                Notify("Update v" + available.Version, true);
                return;
            }
            if (state == State.DownloadingZip)
            {
                if (!op.isDone)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt(op.progress * 100f), 0, 99);
                    if (pct != lastPct) { lastPct = pct; Notify($"Downloading {pct}%", false); }
                    return;
                }
                UnityWebRequest req = op.webRequest;
                bool ok = req.result == UnityWebRequest.Result.Success;
                string err = req.error;
                req.Dispose();
                op = null;
                if (!ok) { Fail("Download Failed", err); return; }
                if (!string.IsNullOrEmpty(available.ExpectedSha256))
                {
                    BeginVerifyAndExtract();
                    return;
                }
                if (string.IsNullOrEmpty(available.Sha256Url))
                {
                    Fail("Checksum Missing", "Release did not provide a SHA-256 checksum.");
                    return;
                }
                UnityWebRequest hreq = BuildGet(available.Sha256Url);
                hreq.timeout = 20;
                op = hreq.SendWebRequest();
                state = State.DownloadingHash;
                Notify("Checking Hash...", false);
                return;
            }
            if (state == State.DownloadingHash)
            {
                if (!op.isDone) return;
                UnityWebRequest req = op.webRequest;
                bool ok = req.result == UnityWebRequest.Result.Success && TryApplyChecksumText(available, req.downloadHandler.text);
                string err = req.error;
                req.Dispose();
                op = null;
                if (!ok)
                {
                    Fail("Checksum Failed", string.IsNullOrEmpty(err) ? "Could not parse release .sha256 checksum." : err);
                    return;
                }
                BeginVerifyAndExtract();
            }
        }

        public void Dispose()
        {
            if (op != null && op.webRequest != null)
            {
                op.webRequest.Abort();
                op.webRequest.Dispose();
            }
            op = null;
            prepTask = null;
        }

        void BeginVerifyAndExtract()
        {
            string expected = available != null ? available.ExpectedSha256 : null;
            if (string.IsNullOrEmpty(expected))
            {
                Fail("Checksum Missing", "Release checksum is empty.");
                return;
            }
            state = State.Preparing;
            Notify("Verifying & Extracting...", false);
            string localZip = zipPath;
            string extractDir = Path.Combine(workDir, "extracted");
            prepTask = Task.Run(() =>
            {
                try
                {
                    if (!VerifySha256(localZip, expected))
                        return (false, "Hash Mismatch", "Downloaded zip SHA-256 did not match release checksum.", null);
                    ZipFile.ExtractToDirectory(localZip, extractDir);
                    string stageDir = FindExtractedAppRoot(extractDir);
                    if (string.IsNullOrEmpty(stageDir))
                        return (false, "Invalid Archive", "WackyTown.exe not found inside update archive.", null);
                    return (true, (string)null, (string)null, stageDir);
                }
                catch (Exception e)
                {
                    return (false, "Update Failed", e.Message, null);
                }
            });
        }

        void LaunchApplyAndQuit(string stageDir)
        {
            state = State.Applying;
            try
            {
                string exeName = CurrentExeName();
                string installDir = ResolveInstallDirectory(Application.dataPath);
                if (!ValidateInstallTarget(installDir, exeName))
                {
                    Fail("Invalid Install", "Install folder validation failed for dataPath: " + Application.dataPath);
                    return;
                }
                string scriptPath = Path.Combine(workDir, "apply-update.ps1");
                File.WriteAllText(scriptPath, BuildApplyScript(Process.GetCurrentProcess().Id, stageDir, installDir, exeName), Encoding.UTF8);

                Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + scriptPath + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                Notify("Restarting...", false);
                Application.Quit();
            }
            catch (Exception e)
            {
                Fail("Update Failed", e.Message);
            }
        }

        static string CurrentExeName()
        {
            try
            {
                string exeName = Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName);
                return string.IsNullOrEmpty(exeName) ? "WackyTown.exe" : exeName;
            }
            catch
            {
                return "WackyTown.exe";
            }
        }

        void Fail(string buttonLabel, string detail)
        {
            UnityEngine.Debug.LogWarning("[GitHubUpdater] " + buttonLabel + ": " + detail);
            state = State.Failed;
            Notify(buttonLabel, false);
        }

        void Notify(string label, bool interactable) => OnUiChanged?.Invoke(label, interactable);

        static UnityWebRequest BuildGet(string url)
        {
            UnityWebRequest req = UnityWebRequest.Get(url);
            req.SetRequestHeader("User-Agent", "WackyTown/" + Application.version);
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            return req;
        }

        static bool CanWriteToDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            string probe = Path.Combine(dir, ".wt_write_probe_" + Guid.NewGuid().ToString("N"));
            try { File.WriteAllText(probe, "ok"); File.Delete(probe); return true; }
            catch { return false; }
        }
    }
}
#endif
