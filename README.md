# NIGHTFALL ULTRA — v0.3.0

Original third-person Android ARM64 survival-horror game project built for **Unity 6 (`6000.0.32f1`) + Universal Render Pipeline (`17.0.3`)**, set in the rain-swept abandoned village of **Ravenshollow**.

> **Status Notice (Honest Engineering Disclosure)**
> - This repository was upgraded directly from your recovered **v0.2.0 baseline** (preserved intact on branch `main` at commit `9dbba2d`, tagged `v0.2.0-backup`).
> - Previous lost v0.3.0 assets from another isolated session were **not** recovered and are **not** claimed as recovered. All v0.3.0 textures, audio, 3D OBJ models, shaders, scripts, UI art, and docs here are **newly created, 100% original procedural assets** (MIT License) or verified upgrades from v0.2.0.
> - **Unity Editor is not installed in the build VM**, so C# scripts, shaders, scene setup, and APK/AAB builds have **not** been compiled or runtime-tested on device yet.

## Project Status Breakdown

| Category | Items |
|---|---|
| **Implemented (in repository)** | Complete modular C# gameplay architecture (`GameManager`, `WorldBuilder`, `PlayerController`, `EnemyAI`, `InventorySystem`, `ObjectiveManager`, `Interactable`, `CharacterRig`, `AudioManager`, `GraphicsManager`, `SaveSystem`, `HudController`); Ravenshollow multi-zone village map (South Road, Farmhouse, Village Plaza, Chapel + 3-Switch Circuit Puzzle, Crypt Cellar, Substation + Generator, Boss Courtyard + Escape Gate); 3 weapons (Pistol, Shotgun, Carbine Rifle); 4 enemy types (Walker, Runner, Brute, Iron Warden Boss with Phase 2 enrage & charge); 4 scalable URP quality presets (Low/Medium/High/Ultra) + dynamic resolution + Android thermal scaling bridge; 103+ files including PBR Albedo/Normal/Mask PNGs, App Icon, Splash/Title art, 18 original 3D OBJ models, 24 synthesized 44.1 kHz WAV audio files, 3 custom URP HLSL shaders; Android ARM64 `BuildScript` (APK & AAB) & `LookBuilder`; Git LFS & GitHub Actions workflow. |
| **Tested & Verified here** | v0.2.0 ZIP integrity (`unzip -t`) & SHA-256 checksum; exact untouched v0.2.0 baseline commit & tag pushed to GitHub; procedural texture/model/audio generation completed cleanly; C# namespace/class consistency & reference audit; Git LFS rules & pushed file/object verification on GitHub. |
| **Not tested (requires Unity Editor / Android device)** | Unity 6 C# compilation (`6000.0.32f1` / URP `17.0.3`), HLSL shader compilation on Adreno 750 / Vulkan / GLES3, NavMesh baking & runtime gameplay feel, save/load round-trip on device, sustained 60 FPS & thermal profiling on Snapdragon 8 Gen 3, APK/AAB build output. |
| **Requires manual setup** | Open project in Unity 6 (`6000.0.32f1`) with Android Build Support (SDK/NDK/OpenJDK); set **Active Input Handling = Both**; run menu **`Nightfall > 1. Setup Project`**; configure GitHub Secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) for CI builds; optionally upload `NightfallUltra_source_v0.2_BACKUP.zip` to the `v0.2.0-backup` release (see note in `docs/PROJECT_AUDIT.md`). |

## Quick Start
1. Clone with Git LFS:
   ```bash
   git lfs install
   git clone https://github.com/rex54285-cell/NIGHTFALL-ULTRA.git
   ```
2. Open in **Unity Hub → Unity `6000.0.32f1`** (with Android Build Support).
3. Go to **Edit → Project Settings → Player → Other Settings → Active Input Handling → Both** (restart Editor).
4. Run menu **`Nightfall > 1. Setup Project`** (imports ASTC textures, builds 4 URP pipeline assets, PBR materials, post-processing profile, icon/splash, `Assets/Main.unity`, and Android ARM64 Player Settings).
5. Run menu **`Nightfall > 4. Run Project Self-Check`**.
6. Press **Play** to test in Editor, or **`Nightfall > 2. Build Android APK`**.

See [docs/SETUP_AND_BUILD.md](docs/SETUP_AND_BUILD.md) for complete build, ADB install, and CI secret instructions.

## Campaign Objective (Ravenshollow)
1. Read the **Watchman's Log** on the south road and recover the **Rusty Key**.
2. Enter the **Abandoned Farmhouse** (west) for supplies and read clues.
3. Enter the **Chapel** (east), read the **Circuit Order** note, and throw the 3 breakers in order (**Amber → Crimson → Cobalt**) to unlock the **Iron Crypt Key**.
4. Unlock the **Crypt Cellar** (north-west) for **Power Fuse B** and loot **Power Fuse A** in the **Substation Yard** (north-east).
5. Restore power at the **Main Generator** (re-lights the village lamps and awakens **THE IRON WARDEN**).
6. Defeat **The Iron Warden** in the north courtyard, claim the **Gate Emblem**, unlock the **North Escape Gate**, and escape!

## Controls
- **PC / Editor:** `WASD` Move • Mouse Look • `LMB` Fire • `RMB` Aim • `Shift` Sprint • `C` Crouch • `R` Reload • `E` Interact • `Q` Swap Weapon • `F` Flashlight • `V` Swap Shoulder • `H` Medkit • `B` Battery • `I` / `Tab` Inventory & Notes • `Esc` Pause
- **Android Touch:** Left-side drag joystick • Right-side swipe look • Right/Left edge safe-area buttons (`FIRE`, `AIM`, `RLD`, `USE`, `HEAL`, `SWAP`, `LAMP`, `RUN`, `DUCK`, `INV`, `PAUSE`).

## Documentation
- [CHANGELOG.md](CHANGELOG.md) — v0.2.0 → v0.3.0 changes & bug fixes
- [ASSET_LICENSES.md](ASSET_LICENSES.md) — Complete provenance & license table
- [docs/SETUP_AND_BUILD.md](docs/SETUP_AND_BUILD.md) — Unity 6 setup, Android APK/AAB & GitHub Actions guide
- [docs/PROJECT_AUDIT.md](docs/PROJECT_AUDIT.md) — Exact v0.2.0 recovery audit & SHA-256 verification
