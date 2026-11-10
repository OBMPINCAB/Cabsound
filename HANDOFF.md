# CabSound — handoff (2026-11-10)

Read `CLAUDE.md` (how the owner works, cabinet facts) and `PLAN.md` (approved plan, build order A–J) first.

## Where things stand
- Build steps 1–3, A, B, C done. `dotnet test tests\CabSound.Core.Tests` → 120 passed, 0 failed.
- Step C is on branch `step-c/core-changes` (step B already merged into `main`).
  - If `git` isn't on PATH in the session, use `"C:\Program Files\Git\cmd\git.exe"`.
- **Step B result:** backbox (L R) → sub only; front + rear exciters → shaker only. Details in PLAN.md. Live config.txt is unchanged (restored + hash-verified).
- No `src/CabSound.App` yet.

## Step C — what's in Core now
- `PinVolImport.FromPinVol` → `ImportResult(Calibration, Tables)`: System row = calibration, tables = offsets. Exact values kept even beyond ±10 (5 tables, e.g. TOTAN backbox +20) — owner's choice.
- `VolumeBook`: new tables = System volume + 0 offsets; beyond-limit offsets can only move back toward the limit.
- `CabSoundIncludeFile.Build(table, calibration, subConnected)`: calibration + offset, headroom over written groups only, SUB line only if connected.
- `EqApoConfigSwitcher.UseCabSound` also comments out `Channel: all` preamps (`# Off while CabSound is active: Preamp: -5 dB`); `UsePinVol` restores the file exactly.
- `SafeFileWriter.Write` (temp + rename, no BOM), `SafeFileWriter.Backup` (timestamped `.bak`).
- `CabSoundDataFile` → `CabSound.json` (calibration, SubConnected, SsfLimitDb, tables). The App passes the path next to the exe.

## Decisions made
- Data lives **next to the `.exe`**, so the app must sit in a writable folder (e.g. `C:\vPinball\CabSound`).
- PinVol's files are read-only for CabSound.
- Equalizer APO stays as the engine; CabSound becomes the only UI.
- Dropped: delay alignment, bundled installer. Per-table EQ → 2–3 presets, decided later.

## Open
- **Crossover design** (owner to decide; needed by step I): see PLAN.md "Bass routing result".
- `SsfIncludeFile` (old, no calibration/headroom) is now unused, superseded by `CabSoundIncludeFile`. Ask owner before deleting.

## Next: step D — minimal tray app (PinVol replacement)
- See PLAN.md. Includes grouping rapid presses into one write (not done in Core).

## Things to watch
- `SystemVolume` uses the Windows default device; plan says target the USB card by name/ID (it shows as `Speakers (3- USB Sound Device)`).
- Key/joystick handlers must only queue work (hook thread).
- Commit after each green step.
