# Setup & Android ARM64 Build Guide

## Prerequisites
- **Unity Hub**
- **Unity 6 LTS (`6000.0.32f1`)** with modules:
  - Android Build Support
  - OpenJDK
  - Android SDK & NDK Tools
- **Git** and **Git LFS** (`git lfs install`)

## 1. Clone the Repository
```bash
git lfs install
git clone https://github.com/rex54285-cell/NIGHTFALL-ULTRA.git
cd NIGHTFALL-ULTRA
git lfs pull
```

## 2. First Open & Unity Setup
1. Open the cloned folder in **Unity Hub** using **`6000.0.32f1`**.
2. Wait for initial package resolution (`com.unity.render-pipelines.universal: 17.0.3`, `com.unity.ai.navigation: 2.0.5`) and asset import.
3. Set input mode:
   - **Edit → Project Settings → Player → Other Settings → Active Input Handling → `Both`** (click Apply and let Unity restart).
4. Run menu **`Nightfall > 1. Setup Project`**.
   This automatically:
   - Configures ASTC 6x6 Android texture compression & normal map flags
   - Configures Vorbis/ADPCM audio compression
   - Creates all 12 PBR materials (`Assets/Resources/Materials/*.mat`) from the procedural textures
   - Creates 4 URP Pipeline Assets (`URP_Low`, `URP_Medium`, `URP_High`, `URP_Ultra`) + SSAO Renderer
   - Creates the ACES Post-Processing profile (`Assets/Resources/Look.asset`)
   - Applies App Icon (`Assets/Icon.png`) and Splash Screen (`Assets/Resources/UI/SplashScreen.png`)
   - Creates and registers `Assets/Main.unity`
   - Applies Android ARM64 Player Settings (`IL2CPP`, `ARM64`, `Vulkan` + `OpenGLES3`, Landscape Left/Right, API 26–34)
5. Run menu **`Nightfall > 4. Run Project Self-Check`** and confirm PASS in the Console.
6. Press **Play** to test in Editor.

> **Important:** After first open and setup, commit the Unity-generated `Packages/packages-lock.json`, `ProjectSettings/*.asset`, `Assets/Main.unity`, `Assets/Resources/Materials/`, `Assets/Resources/Settings/`, and all `.meta` files to Git!

## 3. Manual Android APK / AAB Build
- **APK (sideload testing):** Menu **`Nightfall > 2. Build Android APK`** → outputs `build/Android/NightfallUltra_v0.3.0.apk`.
- **AAB (Google Play):** Menu **`Nightfall > 3. Build Android AAB`** → outputs `build/Android/NightfallUltra_v0.3.0.aab`.

Before releasing publicly:
1. Update `BuildScript.PackageId` (`com.nightfallstudio.nightfallultra`) to your own unique reverse-DNS package identifier.
2. Configure a release keystore under **Project Settings → Player → Publishing Settings**.

## 4. Install on Snapdragon 8 Gen 3 / Android Device
```bash
adb devices
adb install -r build/Android/NightfallUltra_v0.3.0.apk
```
To test thermal scaling & sustained frame pacing:
1. Enable **Perf / Thermal HUD** in **Settings**.
2. Test each preset (`LOW`, `MEDIUM`, `HIGH`, `ULTRA`) for 15–20 minutes on device watching frame time (`ms`), `Scale %`, and `Thermal` state.

## 5. GitHub Actions CI Builds (Automated Android ARM64)
The workflow `.github/workflows/android.yml` includes two jobs:
1. **`validate`** — runs automatically on every push (no Unity license required).
2. **`build-android`** — runs via `game-ci/unity-builder@v4` **once you configure Unity license secrets** in **GitHub → Repository Settings → Secrets and variables → Actions**:
   - `UNITY_LICENSE` — contents of your activated `.ulf` license file (see [GameCI activation docs](https://game.ci/docs/github/activation))
   - `UNITY_EMAIL` — your Unity account email
   - `UNITY_PASSWORD` — your Unity account password

Trigger manually via **Actions → Android ARM64 Build → Run workflow** and choose `apk` or `aab`.

## 6. Regenerating Procedural Assets
If you tweak textures, audio, or 3D meshes, run from repo root (requires Python 3 + Pillow):
```bash
python3 tools/gen_textures.py .
python3 tools/gen_models.py .
python3 tools/gen_audio.py .
```
(Then move outputs into `Assets/Resources/` as mapped in `ASSET_LICENSES.md` or adjust output paths.)
