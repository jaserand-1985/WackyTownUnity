using System;
using System.IO;
using NUnit.Framework;
using WackyTown.Game;

namespace WackyTown.Tests
{
    public sealed class GitHubUpdaterTests
    {
        [Test]
        public void ParseVersionAndCompareOrdersReleasesProperly()
        {
            Assert.IsTrue(GitHubUpdater.ParseVersion("v0.2", out Version v020));
            Assert.AreEqual(new Version(0, 2, 0), v020);
            Assert.IsTrue(GitHubUpdater.ParseVersion("V1.4.2-rc1", out Version v142));
            Assert.AreEqual(new Version(1, 4, 2), v142);

            Assert.IsTrue(GitHubUpdater.IsNewer("v0.3.0", "0.2.0"));
            Assert.IsTrue(GitHubUpdater.IsNewer("0.2.1", "0.2.0"));
            Assert.IsTrue(GitHubUpdater.IsNewer("v1.0.0", "0.9.9"));
            Assert.IsFalse(GitHubUpdater.IsNewer("v0.2.0", "0.2.0"));
            Assert.IsFalse(GitHubUpdater.IsNewer("v0.1.9", "0.2.0"));
            Assert.IsFalse(GitHubUpdater.IsNewer("not-a-version", "0.2.0"));
        }

        [Test]
        public void ParseReleasePicksWindowsZipDigestAndCompanionHash()
        {
            const string sample = @"{
              ""tag_name"": ""v0.3.0"",
              ""html_url"": ""https://github.com/jaserand-1985/WackyTownUnity/releases/tag/v0.3.0"",
              ""draft"": false,
              ""prerelease"": false,
              ""assets"": [
                {
                  ""name"": ""WackyTown-linux.tar.gz"",
                  ""browser_download_url"": ""https://example.invalid/linux.tar.gz"",
                  ""size"": 100
                },
                {
                  ""name"": ""WackyTown-win-x64.zip"",
                  ""browser_download_url"": ""https://example.invalid/WackyTown-win-x64.zip"",
                  ""digest"": ""sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"",
                  ""size"": 129753429
                },
                {
                  ""name"": ""WackyTown-win-x64.zip.sha256"",
                  ""browser_download_url"": ""https://example.invalid/WackyTown-win-x64.zip.sha256"",
                  ""size"": 90
                }
              ]
            }";

            GitHubUpdater.ReleaseInfo rel = GitHubUpdater.ParseRelease(sample, "0.2.0");
            Assert.IsNotNull(rel);
            Assert.AreEqual("v0.3.0", rel.Tag);
            Assert.AreEqual(new Version(0, 3, 0), rel.Version);
            Assert.AreEqual("WackyTown-win-x64.zip", rel.AssetName);
            Assert.AreEqual("https://example.invalid/WackyTown-win-x64.zip", rel.DownloadUrl);
            Assert.AreEqual("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", rel.ExpectedSha256);
            Assert.AreEqual("https://example.invalid/WackyTown-win-x64.zip.sha256", rel.Sha256Url);

            // Equal or draft/prerelease versions are ignored
            Assert.IsNull(GitHubUpdater.ParseRelease(sample, "0.3.0"));
            Assert.IsNull(GitHubUpdater.ParseRelease(sample.Replace("\"draft\": false", "\"draft\": true"), "0.2.0"));
            Assert.IsNull(GitHubUpdater.ParseRelease(sample.Replace("\"prerelease\": false", "\"prerelease\": true"), "0.2.0"));
        }

        [Test]
        public void VerifySha256AndExtractedAppRootWorkOnDisk()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "wt_upd_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                string nested = Path.Combine(tempDir, "WackyTown-win-x64");
                Directory.CreateDirectory(Path.Combine(nested, "WackyTown_Data"));
                string fakeExe = Path.Combine(nested, "WackyTown.exe");
                File.WriteAllText(fakeExe, "wacky-town-test");

                // Known SHA-256 of UTF-8 "wacky-town-test"
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] h = sha.ComputeHash(File.ReadAllBytes(fakeExe));
                    string hex = BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
                    Assert.IsTrue(GitHubUpdater.VerifySha256(fakeExe, hex + "  WackyTown.exe\n"));
                    Assert.IsFalse(GitHubUpdater.VerifySha256(fakeExe, new string('0', 64)));
                }

                string found = GitHubUpdater.FindExtractedAppRoot(tempDir);
                Assert.AreEqual(nested, found);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void BuildApplyScriptIncludesWaitRobocopyAndRelaunch()
        {
            string script = GitHubUpdater.BuildApplyScript(12345, @"C:\Temp\Stage", @"C:\Games\WackyTown", "WackyTown.exe");
            Assert.IsTrue(script.Contains("$waitPid = 12345"));
            Assert.IsTrue(script.Contains("robocopy $stage $dest /MIR"));
            Assert.IsTrue(script.Contains("Start-Process -FilePath $exe"));
            Assert.IsTrue(script.Contains("WackyTown.exe"));
        }
    }
}
