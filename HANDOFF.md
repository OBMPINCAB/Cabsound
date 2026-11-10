# CabSound — handoff (2026-11-10)

Read `CLAUDE.md` (how the owner works, cabinet facts) and `PLAN.md` (approved plan, build order A–J) first.

## Where things stand
- Build steps 1–3, A, B done. `dotnet test tests\CabSound.Core.Tests` → 99 passed, 0 failed.
- Step B branch `step-b/bass-routing-test` merged into `main` (fast-forward).
  - If `git` isn't on PATH in the session, use `"C:\Program Files\Git\cmd\git.exe"`.
- **Step B result:** backbox (L R) → sub only; front + rear exciters → shaker only. Details in PLAN.md "Confirmed on the cabinet".
- config.txt restored from `backups\config.txt.20261110-060116.bak` and hash-verified. Live config is unchanged.
- New: `Core/TestTone.cs` (tested), `Probe tone backbox|front|rear [seconds] [dBFS] [Hz]` (default device, checks 7.1 mask 0x63F, shared mode through Equalizer APO).
- No `src/CabSound.App` yet.

## Decisions made
- Data (tables, settings, backups, test results) lives **next to the `.exe`**, so the app must sit in a writable folder (e.g. `C:\vPinball\CabSound`).
- PinVol's files are read-only for CabSound.
- Equalizer APO stays as the engine; CabSound becomes the only UI.
- Dropped: delay alignment, bundled installer. Per-table EQ → 2–3 presets, decided later.

## Open
- **Crossover design** (owner to decide; needed by step I, not C/D): see PLAN.md "Bass routing result". Key unknown: does the amp filter bass from its backbox/exciter outputs itself?

## Next: step C — Core changes (tests first)
- Calibration + offsets model, import that subtracts PinVol's "System" row, Sub hidden unless jack connected, switch-over removes the fixed `Preamp: -5 dB`, safe file writer (temp + rename), own data file next to the exe.
- Then **D. Minimal tray app** that replaces PinVol. See PLAN.md.

## Things to watch
- Current code vs plan: `CabSoundIncludeFile.Build` always writes a SUB line, and `EqApoConfigSwitcher` only swaps the Include line (leaves the -5 dB). Both change in step C.
- `SystemVolume` uses the Windows default device; plan says target the USB card by name/ID (it shows as `Speakers (3- USB Sound Device)`).
- Key/joystick handlers must only queue work (hook thread).
- Commit after each green step.
