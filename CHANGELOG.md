# Changelog — NIGHTFALL ULTRA

## [0.3.0] — 2026-12-30
Complete architectural upgrade built directly on top of the recovered `v0.2.0` baseline (`9dbba2d`, tagged `v0.2.0-backup`).

> **Note:** Previous lost v0.3.0 assets from another isolated conversation were not recoverable. All assets listed below were newly generated procedurally in this session (100% original, MIT License) and are **not compiled or runtime-tested** because Unity Editor is not installed in the remote VM.

### Fixed (from v0.2.0 audit)
- **Double `Game` singleton spawn bug** in old `Game.cs` (`sceneLoaded` registered without duplicate guard): replaced with singleton-guarded `GameManager` initialized via `RuntimeInitializeLoadType.AfterSceneLoad`.
- **Read-only URP shadowmap resolution mutation** in old `Hud.cs` (`Urp.mainLightShadowmapResolution = ...` fails to compile in Unity 6 URP 17.0.3): replaced with 4 dedicated URP pipeline assets (`URP_Low`, `URP_Medium`, `URP_High`, `URP_Ultra`) created via `SerializedObject` in `LookBuilder.cs`.
- **Fragile `Enemy.Restore()` warp** when `agent` is disabled or off-NavMesh: added `agent.enabled` and `isOnNavMesh` guards plus explicit dead state preservation.
- **Settings panel `Invert Y` control**: split Sensitivity and Invert Y into separate working toggles.
- **Asset path alignment**: placed runtime-loaded assets under `Assets/Resources/` so `Resources.Load` works cleanly out of the box.

### Added — Gameplay Systems
- Full modular architecture under namespace `NightfallUltra` (`GameTypes`, `GameManager`, `WorldBuilder`, `PlayerController`, `EnemyAI`, `CharacterRig`, `Interactable`, `InventorySystem`, `ObjectiveManager`, `SaveSystem`, `AudioManager`, `GraphicsManager`, `HudController`).
- Connected **Ravenshollow Abandoned Village** level: South Entry Road, Old Well & Cemetery, enterable **West Farmhouse**, enterable **East Chapel**, **NW Crypt Cellar**, **NE Substation Yard**, and **North Boss Courtyard** with **Escape Gate**.
- **3-Switch Belltower Circuit Puzzle** (Amber → Crimson → Cobalt) unlocking the Iron Crypt Key, plus **2-Fuse Main Generator** restoration sequence that re-lights the village lamps.
- **3 Weapons**: M9 Service Pistol, Tactical Shotgun, unlockable Carbine Rifle (with spread, recoil kick, muzzle flash light/sprite, bullet tracer, empty click, reload timer, gunfire noise alert, and hitmarker).
- **4 Enemy Types**: Hollow Walker, Night Stalker (Runner), Armored Brute, and **The Iron Warden** multi-phase Boss (Phase 2 enrage at 50% HP, enraged charge lunge, storm fog color shift, boss health bar, drops Gate Emblem).
- **Player Survival Mechanics**: sprint + stamina bar, crouch (reduced sight/noise radius), flashlight toggle + battery drain + low-battery flicker + volumetric cone, shoulder swap, contextual interaction prompts, damage vignette, low-HP heartbeat pulse.
- **Inventory & Lore Reader**: keys, fuses, medkits, battery cells, and 3 readable field notes.
- **Persistent JSON Save/Load** (`nightfall_save_v3.json`) preserving player transform/angles, vitals, flashlight, weapons, inventory, keys/fuses, read notes, unlocked doors, puzzle state, generator state, boss state, playtime, and all enemy states.
- **Main Menu, Pause, Settings, Inventory, Victory, & Game Over** screens + **Mobile Touchscreen Controls** with safe-area anchored buttons.
- **Graphics & Thermal Scaling**: Low / Medium / High / Ultra presets, dynamic resolution hysteresis loop, Android `PowerManager.getCurrentThermalStatus()` bridge (with frame-time fallback), and toggleable FPS/Thermal overlay.

### Added — Assets, Shaders, Build & CI
- **36+ PNG textures/sprites/branding art** (512×512 PBR Albedo, Normal, and URP MaskMap textures for 12 materials, RainDrop/FogPuff/MuzzleFlash/BloodSplatter/Crosshair sprites, 1024×1024 `Icon.png`, `SplashScreen.png`, `TitleBackdrop.png`, `NoiseOverlay.png`).
- **18 Original Procedural 3D OBJ Models** (`VillageHouse`, `StreetLamp`, `GraveCross`, `WoodenCrate`, `SteelBarrel`, `GeneratorConsole`, `IronGateArch`, `OldWell`, `DeadTree`, 4 Pickups, 3 Weapons, and 4 Character/Enemy silhouettes in `Assets/Resources/Models/Characters/`).
- **24 Synthesized 44.1 kHz 16-bit PCM WAV Audio Files** (seamless rain & horror drone loops, weapons, reload, footsteps, pickup, doors, power on, puzzle chimes, enemy/boss roars, thunder, heartbeat, heal, UI ticks).
- **3 Custom URP HLSL Shaders**: `WetPuddle.shader` (animated raindrop ripples & Fresnel reflection), `VolumetricCone.shader`, and `HorrorFogCard.shader`.
- **Reproducibility scripts** in `tools/` (`gen_textures.py`, `gen_models.py`, `gen_audio.py`).
- **Android ARM64 Build & CI**: upgraded `BuildScript.cs` (APK + AAB + Self-Check, Vulkan + OpenGLES3, IL2CPP, ARM64, API 26–34, landscape lock), `LookBuilder.cs` (ASTC 6x6 Android overrides, Vorbis/ADPCM audio compression), expanded `.gitattributes` Git LFS rules, `ProjectSettings/EditorBuildSettings.asset`, and upgraded `.github/workflows/android.yml`.
- **Docs**: `ASSET_LICENSES.md`, `docs/SETUP_AND_BUILD.md`, `docs/PROJECT_AUDIT.md`.

## [0.2.0] — Preserved Baseline (`v0.2.0-backup`)
- Exact untouched recovery of `NightfallUltra_source_v0.2.zip` (17 files, 25 ZIP entries, SHA-256 `1b98086c592b3f7aabf1518420440c7e7880d93c3bbeb769305de8d0763bede7`).
- Preserved permanently at commit `9dbba2d` (tag `v0.2.0-backup`).
