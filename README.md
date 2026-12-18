# Wacky Town Unity

Unity **6000.7.0f1** (URP **17.7.0**) Windows & cross-platform driving game (`v0.2.1`) built in plush fabric & canyon aesthetics. See [CHANGELOG.md](CHANGELOG.md) for full release history.

## Opening & Running

1. Open this folder (`WackyTownUnityTest`) in **Unity 6000.7.0f1**.
2. Open `Assets/Scenes/Game.unity` and press **Play** (the menu UI is constructed dynamically in code by `FrontEnd` / `MenuView`).
3. To run the automated EditMode suite via CLI:
   ```powershell
   Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml
   ```

## Android APK (sideload)

Add **Android Build Support** to Unity **6000.7.0f1** in Unity Hub (it brings the Android SDK, NDK and OpenJDK). Then build with **Wacky Town > Build Android APK** in the Editor, or from this folder:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath . -executeMethod WackyTown.Tools.AndroidBuild.BuildApk -logFile Builds\Android\build.log
```

The APK is written to `Builds\Android\WackyTown-<version>.apk`. Copy it to the phone, open it, and allow installs from that app when Android asks. The build is arm64 with IL2CPP, landscape on phones, and uses the package `com.DefaultCompany.WackyTown` (Android 8.0 or newer). It is signed with Unity's debug key, so it is for sideloading, not Google Play. The Windows updater is not in Android builds.

## Auto-Updating from GitHub Releases (PC)

Windows standalone builds check [`https://api.github.com/repos/jaserand-1985/WackyTownUnity/releases/latest`](https://api.github.com/repos/jaserand-1985/WackyTownUnity/releases/latest) once on startup (`GitHubUpdater.cs`). When a newer release tag containing `WackyTown-win-x64.zip` is published, an **Update vX.Y.Z** button appears in the top-right corner of the title screen: clicking downloads the archive into `%TEMP%`, verifies its SHA-256 checksum, mirrors the updated files once the game closes, and relaunches `WackyTown.exe`.

To package a new release archive locally:
```powershell
.\tools\Package-Release.ps1 -Version 0.2.1
```
Upload `WackyTown-win-x64.zip` and `WackyTown-win-x64.zip.sha256` from `Builds\Releases\v0.2.0\` to a matching GitHub Release (`tag v0.2.0`).

## Game Modes

- **Joyride:** Explore Wacky Town, Skyline Pass, Summit City, Christmas Town, and Frightlight Hollow with regional shortcuts (`M`, `J`, `K`, `L`, `B`) and terrain streaming.
- **Checkpoint Race & Beat the Clock — Town (14 courses):** City circuits, mountain & Christmas passes, and inter-town highway races (`10–14`).
- **Checkpoint Race & Beat the Clock — Stunt Park (30 courses):** Original stunt tracks through Tier 4 technical and Trackmania-inspired courses (`28 · Desert Spaghetti`, `29 · Canyon Switchback`, `30 · Twin-Tower Spire`).

## Tracked Folders

- `Assets/` (including `Assets/WackyTownPort/` game scripts, shaders, tests, and streaming terrain data)
- `Packages/` (`manifest.json`, `packages-lock.json`)
- `ProjectSettings/`
- `tools/Package-Release.ps1`

Local generated folders (`Library/`, `Builds/`, `Logs/`, `UserSettings/`, `Installers/`, `Screenshots/`) and `*.csproj` / `*.slnx` files are excluded via `.gitignore`.
