# Build runbook — PICO Space Pro Unity track (Cup Toss)

Everything needed to rebuild, deploy and verify without re-searching. Resolved 2026-12-09.

## Resolved tool versions (do not re-resolve unless a new release is wanted)

| Tool | Version | Location |
|---|---|---|
| Unity Editor | **6000.6.12f1** (rev `ab2f669eaf9f`) | `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe` (Android/SDK/NDK/OpenJDK modules installed) |
| Unity CLI | 1.3.0 (beta) | on PATH via PowerShell (`unity`) |
| pico-cli | **1.0.0** (`@picoxr/pico-cli`) | `E:\SpaceProgram\tools\node_modules\.bin\pico-cli` |
| PICO Emulator | **6.3.0** oversea/global win64 | managed by pico-cli: `~/.pico/6.3/emulator` |
| PICO Unity SDK | `com.bytedance.pico.xr` 6.3.2 | project `Packages/manifest.json` (git dep, commit `463d59614f7e`) |
| Android SDK / adb | Platform 35 | `C:\Users\Barthelemy.M\AppData\Local\Android\Sdk` |

## Project

- Path: `C:\Projets\PICO-Space-Program-MR_Aquarium\PICO-Space-Program-MR_Aquarium`
- Editor: 6000.6.12f1 (`ProjectSettings/ProjectVersion.txt`)
- Required scripting define (both Android + Standalone): `ENABLE_PICO_XR_SDK` — the whole PICO SDK compiles behind it. If compile errors like `PXR_HandTracking does not exist` appear, this define was dropped (the 6.6 upgrade does that); re-add in Project Settings > Player > Scripting Define Symbols.
- `com.unity.modules.vr` must NOT be in `Packages/manifest.json` (removed in Unity 6.6).
- PXR build validation requires Application Entry Point = **Activity** (set automatically by the builder).

## Build nomenclature (mandatory)

Every build: increment the version in Unity Player Settings, output APK as

```
C:\Projets\Build_PICO-Space-Program-MR_Aquarium\<BuildName>_<version>.apk
```

e.g. `CupToss_0.1.1.apk`. `CupTossApkBuilder.BuildApk` does the increment + naming automatically.

## Build command

```
"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -nographics -quit \
  -projectPath "C:\Projets\PICO-Space-Program-MR_Aquarium\PICO-Space-Program-MR_Aquarium" \
  -executeMethod CupTossApkBuilder.BuildApk -logFile E:\SpaceProgram\logs\build.log
```

Notes: only one Unity instance may hold the project (close the editor GUI first, or delete stale `Temp/UnityLockfile` after killing stray `Unity.exe` processes). Build log: `E:\SpaceProgram\logs\`.

## Emulator deploy + run (pico-cli)

```
PICO=E:\SpaceProgram\tools\node_modules\.bin\pico-cli
$PICO emulator start --avd Pico_OS6_CupToss        # boots, waits for ADB (first boot slow)
$PICO emulator status                               # expect: emulator-5554, ADB online
$PICO app install "C:\Projets\Build_PICO-Space-Program-MR_Aquarium\CupToss_<ver>.apk" -r -g
$PICO app launch com.picospaceprogram.cuptoss -d emulator-5554
$PICO capture screenshot -d emulator-5554 --spatial --size 1920x1080   # verify visually
$PICO emulator input mode eye_hand                  # hand input mode
```

- App package: `com.picospaceprogram.cuptoss`, activity `com.unity3d.player.UnityPlayerActivity`
- AVD: `Pico_OS6_CupToss` (PICO Emulator 6.3.0), serial `emulator-5554`
- Verify: process alive (`adb -s emulator-5554 shell ps -A | grep cuptoss`), 60 FPS in logcat `PxrMetric`, no `FATAL`/`AndroidRuntime` crash, >60 s stable.
- VST background is simulated (`pico-cli emulator config get background` → e.g. `bedroom_day`).

## State / logs

- Checkpoint: `E:\SpaceProgram\SETUP-UNITY-RESUME.md` + `setup-unity-state.json`
- Logs/screenshots: `E:\SpaceProgram\logs\`
- Git: LFS enabled; never commit `Library/`, `Temp/` (gitignored now).
