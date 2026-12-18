# Wacky Town Unity

Unity **6000.7.0f1** (URP **17.7.0**) Windows & cross-platform driving game built in plush fabric & canyon aesthetics.

## Opening & Running

1. Open this folder (`WackyTownUnityTest`) in **Unity 6000.7.0f1**.
2. Open `Assets/Scenes/Game.unity` and press **Play** (the menu UI is constructed dynamically in code by `FrontEnd` / `MenuView`).
3. To run the automated EditMode suite via CLI:
   ```powershell
   Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml
   ```

## Game Modes

- **Joyride:** Explore Wacky Town, Skyline Pass, Summit City, Christmas Town, and Frightlight Hollow with regional shortcuts (`M`, `J`, `K`, `L`, `B`) and terrain streaming.
- **Checkpoint Race & Beat the Clock — Town (14 courses):** City circuits, mountain & Christmas passes, and inter-town highway races (`10–14`).
- **Checkpoint Race & Beat the Clock — Stunt Park (29 courses):** Original stunt tracks through Tier 4 technical and Trackmania-inspired courses (`28 · Desert Spaghetti`, `29 · Canyon Switchback`).

## Tracked Folders

- `Assets/` (including `Assets/WackyTownPort/` game scripts, shaders, tests, and streaming terrain data)
- `Packages/` (`manifest.json`, `packages-lock.json`)
- `ProjectSettings/`

Local generated folders (`Library/`, `Builds/`, `Logs/`, `UserSettings/`, `Installers/`, `Screenshots/`) and `*.csproj` / `*.slnx` files are excluded via `.gitignore`.
