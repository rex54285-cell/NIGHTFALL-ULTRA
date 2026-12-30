# Asset Licenses & Provenance — NIGHTFALL ULTRA v0.3.0

Every asset included in this repository is **100% original** and generated specifically for **NIGHTFALL ULTRA** under the project's **MIT License** (see [LICENSE](LICENSE)).

- **Zero copyrighted Resident Evil assets** (no characters, models, maps, textures, audio, music, or logos).
- **Zero unverified third-party binaries.**

## Included Original Assets

| Category | Location | Count | Creation Method | License |
|---|---|---|---|---|
| PBR Albedo / Normal / Mask Maps (512×512 PNG & 256×256 PNG) | `Assets/Resources/Textures/*.png` | 30 files | Procedurally synthesized via `tools/gen_textures.py` (tileable multi-octave FBM, height-to-normal, metallic/AO/smoothness mask maps) | MIT (Project Original) |
| VFX & HUD Sprites (RGBA PNG) | `Assets/Resources/Sprites/*.png` | 5 files | Procedurally drawn via `tools/gen_textures.py` (`Crosshair`, `MuzzleFlash`, `FogPuff`, `RainDrop`, `BloodSplatter`) | MIT (Project Original) |
| App Icon & UI Branding Art (PNG) | `Assets/Icon.png`, `Assets/Resources/UI/*.png` | 4 files | Procedurally illustrated via `tools/gen_textures.py` (`Icon` 1024×1024, `SplashScreen` 1280×720, `TitleBackdrop` 1280×720, `NoiseOverlay` 256×256) | MIT (Project Original) |
| 3D Environment, Prop, Pickup & Weapon Meshes (OBJ) | `Assets/Resources/Models/*.obj` | 16 files | Procedurally constructed with UVs and face normals via `tools/gen_models.py` | MIT (Project Original) |
| 3D Character & Enemy Meshes (OBJ) | `Assets/Resources/Models/Characters/*.obj` | 4 files | Procedurally constructed original humanoid silhouettes via `tools/gen_models.py` (`PlayerSurvivor`, `EnemyWalker`, `EnemyRunner`, `EnemyBruteBoss`) | MIT (Project Original) |
| Horror SFX & Ambient Loops (16-bit 44.1 kHz Mono WAV) | `Assets/Resources/Audio/*.wav` | 24 files | Procedurally synthesized via `tools/gen_audio.py` (filtered noise, oscillators, envelopes, crossfade loops) | MIT (Project Original) |
| Custom URP HLSL Shaders | `Assets/Shaders/*.shader` | 3 files | Hand-written original ShaderLab/HLSL for Unity URP 17 (`WetPuddle`, `VolumetricCone`, `HorrorFogCard`) | MIT (Project Original) |
| Gameplay & Editor C# Scripts | `Assets/Scripts/*.cs`, `Assets/Editor/*.cs` | 15 files | Project original (upgraded from v0.2.0 MIT baseline) | MIT (Project Original) |

## Honest Quality Note on Procedural Assets
The included `.obj` meshes, synthesized `.wav` files, and procedural PBR `.png` textures provide a complete, legally clean, playable baseline with zero missing-asset placeholders. They are **not** photogrammetry scans, AAA studio recordings, or motion-captured characters.

## Optional Third-Party Upgrades (Not Included)
If you later replace the procedural characters/audio/textures with external packs, verify each item's license individually and record it here:
- **Poly Haven** (`https://polyhaven.com`) — CC0 HDRIs, PBR textures, and 3D props
- **ambientCG** (`https://ambientcg.com`) — CC0 PBR material sets
- **Quaternius** (`https://quaternius.com`) — CC0 low/mid-poly rigged characters
- **Freesound.org** — filter strictly for **CC0** audio recordings
- **Mixamo** (`https://mixamo.com`) — Adobe terms (check redistribution rules before committing raw files to any public repo)

Character Animator drop-in hook: place rigged prefabs at `Assets/Resources/Characters/` named `Player`, `Walker`, `Runner`, `Brute`, `WardenBoss` with Animator parameters: float `Speed`, bool `Aim`, triggers `Shoot`, `Reload`, `Hit`, `Die`, `Attack`.
