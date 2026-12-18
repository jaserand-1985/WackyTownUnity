param(
    [string]$Version = '',
    [string]$UnityExe = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe',
    [switch]$Publish,
    [switch]$AllowDirty
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path $UnityExe)) { throw "Unity Editor not found at: $UnityExe" }

$dirty = git -C $repoRoot status --porcelain
if ($dirty -and -not $AllowDirty) {
    throw "Working tree has uncommitted changes. Commit first or pass -AllowDirty.`n$dirty"
}

$settingsPath = Join-Path $repoRoot 'ProjectSettings\ProjectSettings.asset'
if (-not $Version) {
    $m = Select-String -Path $settingsPath -Pattern 'bundleVersion:\s*([0-9]+\.[0-9]+\.[0-9]+)' | Select-Object -First 1
    if (-not $m) { throw "Could not read bundleVersion from $settingsPath and -Version was not provided." }
    $Version = $m.Matches[0].Groups[1].Value
}

$builtCommit = (git -C $repoRoot rev-parse HEAD).Trim()
if (-not $builtCommit) { throw 'Could not resolve current git HEAD commit.' }

$releaseDir = Join-Path $repoRoot "Builds\Releases\v$Version"
$stageDir = Join-Path $releaseDir 'WackyTown-win-x64'
$zipPath = Join-Path $releaseDir 'WackyTown-win-x64.zip'
$shaPath = Join-Path $releaseDir 'WackyTown-win-x64.zip.sha256'
$logPath = Join-Path $releaseDir 'Build.log'

if (Test-Path $stageDir) { Remove-Item -Path $stageDir -Recurse -Force }
if (Test-Path $zipPath) { Remove-Item -Path $zipPath -Force }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

$editorDir = Join-Path $repoRoot 'Assets\Editor'
$hadEditorDir = Test-Path $editorDir
New-Item -ItemType Directory -Force -Path $editorDir | Out-Null
$tempScript = Join-Path $editorDir 'ReleaseBuildTemp.cs'
$outExe = (Join-Path $stageDir 'WackyTown.exe').Replace('\', '\\')

@"
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuildTemp
{
    public static void Build()
    {
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = "$outExe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        Debug.Log($"[ReleaseBuild] result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} size={summary.totalSize}");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            EditorApplication.Exit(1);
    }
}
"@ | Set-Content -Path $tempScript -Encoding UTF8

try {
    $p = Start-Process -FilePath $UnityExe -ArgumentList @(
        '-batchmode', '-projectPath', $repoRoot,
        '-executeMethod', 'ReleaseBuildTemp.Build',
        '-quit', '-logFile', $logPath
    ) -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "Unity build failed with exit code $($p.ExitCode). See $logPath" }
    Select-String -Path $logPath -Pattern '\[ReleaseBuild\]' | ForEach-Object { Write-Output $_.Line }
}
finally {
    Remove-Item -Path $tempScript -Force -ErrorAction SilentlyContinue
    Remove-Item -Path ($tempScript + '.meta') -Force -ErrorAction SilentlyContinue
    if (-not $hadEditorDir -and (Test-Path $editorDir) -and ((Get-ChildItem -Force $editorDir | Measure-Object).Count -eq 0)) {
        Remove-Item -Path $editorDir -Force -ErrorAction SilentlyContinue
        Remove-Item -Path (Join-Path $repoRoot 'Assets\Editor.meta') -Force -ErrorAction SilentlyContinue
    }
}

foreach ($pattern in @('*_BurstDebugInformation_DoNotShip', '*_BackUpThisFolder_ButDontShipItWithYourGame')) {
    Get-ChildItem -Path $stageDir -Directory -Filter $pattern -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
Start-Sleep -Seconds 2
$zipped = $false
for ($attempt = 1; $attempt -le 6; $attempt++) {
    try {
        if (Test-Path $zipPath) { Remove-Item -Path $zipPath -Force }
        [System.IO.Compression.ZipFile]::CreateFromDirectory($stageDir, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)
        $zipped = $true
        break
    }
    catch {
        if ($attempt -eq 6) { throw }
        Start-Sleep -Seconds 2
    }
}
if (-not $zipped) { throw "Failed to create $zipPath" }
$hash = (Get-FileHash -Path $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash *WackyTown-win-x64.zip" | Set-Content -Path $shaPath -Encoding ASCII

$arch = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $hasExe = $arch.Entries | Where-Object { $_.FullName -eq 'WackyTown.exe' }
    if (-not $hasExe) { throw 'Release zip is missing WackyTown.exe' }
    $leaked = $arch.Entries | Where-Object { $_.FullName -match 'DoNotShip|DontShipItWithYourGame' }
    if ($leaked) { throw "Release zip contains unwanted debug folder: $($leaked[0].FullName)" }
}
finally { $arch.Dispose() }

$localPlay = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'Builds\TownTrackmaniaTracks'))
$buildsRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'Builds')) + [System.IO.Path]::DirectorySeparatorChar
if ((Test-Path $localPlay) -and $localPlay.StartsWith($buildsRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    $hasOldExe = Test-Path (Join-Path $localPlay 'WackyTown.exe')
    $isEmpty = ((Get-ChildItem -Force $localPlay | Measure-Object).Count -eq 0)
    if ($hasOldExe -or $isEmpty) {
        robocopy $stageDir $localPlay /MIR /R:3 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy to Builds\TownTrackmaniaTracks failed: $LASTEXITCODE" }
    }
}

$mb = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Output "Packaged v$Version from $builtCommit ($mb MB): $zipPath"
Write-Output "SHA-256 ($shaPath): $hash"

if ($Publish) {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        throw 'GitHub CLI (gh) is not installed. Upload WackyTown-win-x64.zip and WackyTown-win-x64.zip.sha256 at https://github.com/jaserand-1985/WackyTownUnity/releases/new'
    }
    gh release create "v$Version" $zipPath $shaPath --repo jaserand-1985/WackyTownUnity --target $builtCommit --title "Wacky Town v$Version" --generate-notes
}
