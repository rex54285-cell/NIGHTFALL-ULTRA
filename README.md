# Nightfall Ultra 0.2.0
**Status: never compiled, run, or built. Expect possible errors on first open.**

## Open and test
1. Install Unity 6 (6000.0 LTS) with Android Build Support, SDK/NDK and OpenJDK.
2. Add this folder in Unity Hub and open it.
3. Edit > Project Settings > Player > Active Input Handling: **Both** (restart).
4. Menu **Nightfall > 1. Setup Project** (creates URP asset, material, scene).
5. Press Play. WASD, mouse, LMB fire, RMB aim, R reload, E use, H heal, Q swap, Esc menu.

Goal: take the yellow fuse, use it at the cyan panel, pass the gate.

## Build
Menu **Nightfall > 2. Build APK**, output in `build/Android/`. Change the package id in `BuildScript.cs`.
CI: add secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, then push (see game.ci activation docs).
Commit `Packages/packages-lock.json`, `ProjectSettings/` and all `.meta` files after the first open.

## Test checklist
Movement, camera collision, both weapons, reload, enemy chase/attack, pickups, gate, save/load, restart,
each preset, then 20 minutes on a Snapdragon 8 Gen 3 device watching frame time and heat (60 FPS is a target, unmeasured).

## Install the APK
Enable USB debugging, then `adb install -r build/Android/NightfallUltra.apk`.

## Characters (optional, not included)
Put rigged prefabs at `Assets/Resources/Characters/` named `Player`, `Walker`, `Runner`, `Brute`, feet at the origin.
Their Animator Controller needs float `Speed`, bool `Aim`, triggers `Shoot`, `Reload`, `Hit`, `Die`, `Attack`.
Without them, capsules are used.

## Limitations
No 3D character models or clips, audio, cutscenes, story, or scanned/photoreal assets. Buildings, rubble and trees
are built from primitives with generated textures. No terrain, volumetric fog, contact shadows or motion blur.
The boss is a foundation only. See `ASSETS.md`.
