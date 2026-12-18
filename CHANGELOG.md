# Wacky Town Changelog

## v0.2.2 (2026-12-18)

### HUD & Graphics Settings
- **In-Game FPS Counter Fix (`MenuView.cs`, `ScenicGraphics.cs`):** Moved the FPS counter onto a dedicated non-raycast overlay canvas (`FPS Overlay`, sorting order `35`, safe-area top-center) so hiding menus on drive launch (`HideAll()`) no longer hides the FPS counter during Joyride, Checkpoint Race, Beat the Clock, or Stunt Park. Also enabled the FPS counter toggle in Unity Editor Play Mode without dirtying URP assets, with regression coverage in `FpsCounterTests.cs`.

## v0.2.1 (2026-12-18)

### Shader & Direct3D 12 PSO Precompilation
- **Traced DX12 Pipeline State Objects (`Assets/Resources/Shaders/WackyTownPSO.graphicsstate`):** Recorded **49 shader variants** and **77 DX12 PSO graphics states** across all **17 active shaders** (all 7 custom `WackyTown/*` shaders plus UI, TextMesh Pro, and URP SSAO/Bloom/UberPost/CopyDepth/CoreBlit passes) across regions, weather, lighting, quality tiers, and Stunt Park tracks.
- **Preloaded Shader Variants (`Assets/Resources/Shaders/WackyTownShaders.shadervariants`):** Wired all **7 custom shaders** (**58 variants**) into `ProjectSettings/GraphicsSettings.asset` (`m_PreloadedShaders`) alongside `m_GraphicsStateCollection` (`m_WarmupAsync: 1`) as a cross-backend fallback for DX11 / non-parallel-PSO systems.
- **Asynchronous Startup Prewarmer (`ShaderPrewarmer.cs`, `ShaderPrecompileSetup.cs`):** Starts parallel background DX12 PSO compilation right after `ScenicGraphics.Apply()` (`0.1 ms` main-thread overhead on RTX 2060 SUPER), polls completion on the title screen, ensures readiness on launch, and adds an opt-in `-traceShaders <path>` recorder tour + `Wacky Town > Rebuild shader warmup assets` Editor tool.

### Android
- **Android APK build (`AndroidBuild.cs`):** `Wacky Town > Build Android APK`, or the batch command in the README, builds the Game scene as `Builds/Android/WackyTown-0.2.1.apk` for sideloading: arm64, IL2CPP, package `com.DefaultCompany.WackyTown`, Android 8.0 (API 26) or newer, landscape on phones.
- **Windows updater left out of Android:** `GitHubUpdater.cs` compiles only for Windows standalone builds and the Editor, and `FrontEnd.cs` guards its calls the same way, so the Android player has no updater code.

## v0.2.0 (2026-12-17)

### Auto-Updater & Menu Polish
- **GitHub Releases Auto-Updater (`GitHubUpdater.cs`):** Standalone Windows builds check `https://api.github.com/repos/jaserand-1985/WackyTownUnity/releases/latest` on startup, display the installed version pill (`v0.2.0`) in the top-left of the title screen, and surface a top-right `Update vX.Y.Z` button whenever a newer release with a Windows zip and SHA-256 checksum is published. Clicking downloads into `%TEMP%`, verifies SHA-256 off the main thread (failing closed if no checksum can be read), verifies the resolved game folder and staged `WackyTown.exe` + `WackyTown_Data`, mirrors the game folder via detached PowerShell + `robocopy` after exit, and relaunches automatically (falling back to opening the release URL if installed in a read-only folder).
- **Release Packaging (`tools/Package-Release.ps1`):** Refuses dirty trees unless `-AllowDirty` is passed, pins GitHub releases to the exact built commit (`--target`), builds standalone Windows x64, produces `WackyTown-win-x64.zip` + `WackyTown-win-x64.zip.sha256`, and verifies archive integrity.
- **Course List Navigation (`UiKit.cs`, `MenuView.cs`, `FrontEnd.cs`, `DriveInput.cs`):** Added a visible vertical scrollbar beside course cards, increased mouse-wheel sensitivity (`48f`), added `Town (14)` / `Stunt Park (30)` tab counts, and enabled keyboard scrolling (`Up`/`Down`, `W`/`S`, `PageUp`/`PageDown`, `Home`/`End`).
- **Alpine Altitude Sign Scaling (`HighRoute.cs`):** Scaled highway elevation signs by `4.6x` at the display boundary so leaving town through the first tunnel reads `231–462 FT` and snow-capped mountain passes (Valley Lookout, Summit City, and Christmas Pass) read `6,067–7,395 FT`.

### Trackmania Desert & Canyon Series (Courses 28–30)
- **28 · Desert Spaghetti (`desertcoil`):** 540° climbing spiral around a 3-tier terracotta mesa, unrailed high hairpin, plunge into a 19 m loop, calibrated 25–26 m/s stepping stones, opposing unrailed switchbacks, and boost overpass leap.
- **29 · Canyon Switchback (`canyonswitch`):** Elevated 98 m viaduct plunge into an unrailed 180° hairpin, triple progressive stepping-stone islands (25 → 27 → 29 m/s), 68° canyon wall-ride, twin counter-offset loops, chasm jump, and narrow 5.6 m unrailed finish chicane.
- **30 · Twin-Tower Spire (`twintowers`):** Modeled on classic Trackmania Desert stacked circuits—720° climbing concrete spiral around a tiered core, −12° sky viaduct drop into an unrailed 44 m hairpin, calibrated 25 m/s gap, back 17 m vertical loop clear of Tower 1, 540° opposing descending spiral, unrailed 145° ground switchbacks, and 38 m/s boost leap to a 6.2 m unrailed finish.

### Highway Traffic, Inter-Town Races & Technical Tracks (2026-12-17)
- **Northern Highway Traffic (`Traffic.cs`):** Extended traffic circuits across Skyline Pass and Frightlight Hollow.
- **5 Inter-Town Highway Races (`HighwayRoute.cs`, `TownCourses.cs`):** Added Town courses `10–14` connecting towns along high-speed passes.
- **Technical Tier 4 Tracks (`TechnicalTracks.cs`):** Added Courses `26` (`Needle Thread`) and `27` (`Clockwork Gauntlet`) requiring speed modulation and braking (`Hold-W` fails on all Tier 4 technical/Trackmania courses).

---

## v0.1.x Foundation (2026-12-14 to 2026-12-16)
- **Outrageous & Tier 4 Challenge Tracks:** Added `22 · Needle Drop`, `23 · Orbit Shift`, `24 · Planet Hopper`, and `25 · Tidal Twister` with custom plush planets, warp gates, and corkscrew landmarks.
- **Terrain Streaming & Fast Travel (`HighPass.cs`, `NorthTravel.cs`):** Queued northbound/southbound region loading ahead of velocity and staged fast-travel shortcuts (`M`, `J`, `K`) eliminating long frame hitches; added closed bottom car geometry across all playable and traffic models.
- **Frightlight Hollow & Shader/Atlas Fixes (`HollowArt.cs`, `SignAtlas.cs`, `ValleyLandscape.shader`):** Integrated Frightlight Hollow, local moss/haze weather transitions, SignAtlas 24-bit depth buffer and Play Mode render-target cleanup fixes, and the dual-tree sync script (`WackyPort/unity/tools/sync-unity-port.ps1` in the companion `WackyPort` workspace).
