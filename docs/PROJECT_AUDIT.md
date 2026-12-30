# Project Recovery & v0.2.0 Archive Audit

## Source Recovery Summary
The earlier session's v0.3.0 artifacts (`22178b10-5b19-4c87-b447-11dc6f4c55c5`) lived on a separate isolated VM and were **not** accessible from this conversation. No claim is made that those old v0.3.0 assets were recovered.

Instead, the user recovered and uploaded the exact **v0.2.0 archive**:
- **Uploaded path:** `/home/antigravity/upload/df1bc248-bf14-4ec5-9812-58d98f7a4ee8/NightfallUltra_source_v0.2-itizfi.zip`
- **Local backup copy:** `/home/antigravity/backups/NightfallUltra_source_v0.2_BACKUP.zip`
- **File size:** 21 KB compressed / 40,778 bytes uncompressed
- **SHA-256:** `1b98086c592b3f7aabf1518420440c7e7880d93c3bbeb769305de8d0763bede7`
- **Integrity (`unzip -t`):** `No errors detected in compressed data`
- **Total ZIP entries:** **25** (8 directories + 17 files)

## Exact 25 Entries Audited
1. `NightfallUltra/` (dir)
2. `NightfallUltra/.gitattributes` (168 B)
3. `NightfallUltra/.github/` (dir)
4. `NightfallUltra/.github/workflows/` (dir)
5. `NightfallUltra/.github/workflows/android.yml` (576 B)
6. `NightfallUltra/README.md` (1,830 B)
7. `NightfallUltra/LICENSE` (1,079 B)
8. `NightfallUltra/.gitignore` (83 B)
9. `NightfallUltra/ProjectSettings/` (dir)
10. `NightfallUltra/ProjectSettings/ProjectVersion.txt` (29 B — `6000.0.32f1`)
11. `NightfallUltra/ASSETS.md` (504 B)
12. `NightfallUltra/CHANGELOG.md` (600 B)
13. `NightfallUltra/Packages/` (dir)
14. `NightfallUltra/Packages/manifest.json` (359 B — URP `17.0.3`, AI Nav `2.0.5`)
15. `NightfallUltra/Assets/` (dir)
16. `NightfallUltra/Assets/Scripts/` (dir)
17. `NightfallUltra/Assets/Scripts/CharacterVisual.cs` (766 B)
18. `NightfallUltra/Assets/Scripts/Enemy.cs` (3,410 B)
19. `NightfallUltra/Assets/Scripts/Game.cs` (9,186 B)
20. `NightfallUltra/Assets/Scripts/Hud.cs` (9,846 B)
21. `NightfallUltra/Assets/Scripts/Player.cs` (4,742 B)
22. `NightfallUltra/Assets/Editor/` (dir)
23. `NightfallUltra/Assets/Editor/LookBuilder.cs` (5,241 B)
24. `NightfallUltra/Assets/Editor/BuildScript.cs` (2,353 B)
25. `NightfallUltra/VERSION` (6 B — `0.2.0`)

## Preservation on GitHub
- The **exact untouched 17 files** from `v0.2.0` were committed as the initial root commit on `main`: **`9dbba2d`** and tagged **`v0.2.0-backup`**.
- **Release asset upload limitation note:** When `gh release create` attempted to upload the binary `.zip` attachment to `uploads.github.com`, the remote environment returned `HTTP 401: Bad credentials` (the GitHub proxy authorizes `api.github.com` and `github.com`, not `uploads.github.com`). The exact v0.2.0 source tree is preserved verbatim in git tag **`v0.2.0-backup`**, and GitHub automatically provides a downloadable ZIP of that exact tag. If desired, you may also attach `NightfallUltra_source_v0.2_BACKUP.zip` manually in the GitHub Release web UI.

## Issues Found in v0.2.0 (Resolved in v0.3.0)
1. **`Game.cs` duplicate bootstrap bug:** `sceneLoaded += ... => new GameObject("Game").AddComponent<Game>()` lacked a singleton guard.
2. **`Hud.cs` read-only URP property write:** `Urp.mainLightShadowmapResolution` / `additionalLightsShadowmapResolution` cannot be assigned directly at runtime in Unity 6 URP `17.0.3`.
3. **No binary assets included:** zero `.png` textures/icons/splashes, zero `.wav` audio, zero 3D `.obj` models, zero custom `.shader` files.
4. **Minimal single-room level:** replaced with connected **Ravenshollow Abandoned Village** (7 distinct zones, 2 enterable buildings, puzzle, crypt, substation, boss courtyard).
5. **Missing survival-horror systems:** added inventory, lore notes, multi-stage objectives, 3rd weapon, sprint/stamina, crouch, flashlight+battery, Boss Phase 2 enrage & charge, audio manager, thermal scaling bridge, and persistent JSON save/load.
