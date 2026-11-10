# CabSound — handoff (2026-11-10)

Read `CLAUDE.md` (how the owner works, cabinet facts) and `PLAN.md` (approved plan, build order A–J) first.

## Where things stand
- Build steps 1–3 done: Core, Platform, Probe. `dotnet test tests\CabSound.Core.Tests` → 89 passed, 0 failed.
- PLAN.md was reviewed and rewritten this session (calibration + per-table offsets, headroom in one place, Sub hidden, new build order).
- **Step A done:** Git 2.56 installed (winget), repo initialised on `main`, first commit `800ff6e`. Author set for this repo only.
  - If `git` isn't on PATH in the session, use `"C:\Program Files\Git\cmd\git.exe"`.
- **Step B (bass routing test): approved by the owner, NOT started.** `config.txt` has not been touched.
- No `src/CabSound.App` yet.

## Decisions made
- Data (tables, settings, backups, test results) lives **next to the `.exe`**, so the app must sit in a writable folder (e.g. `C:\vPinball\CabSound`).
- PinVol's files are read-only for CabSound.
- Equalizer APO stays as the engine; CabSound becomes the only UI.
- Dropped: delay alignment, bundled installer. Per-table EQ → 2–3 presets, decided later.

## Next: step B — bass routing test
Goal: find out which amp inputs feed the sub and shaker, because config.txt cuts everything below 90 Hz on all six wired channels and may be starving them.

1. Back up `C:\Program Files\EqualizerAPO\config\config.txt` (timestamped copy; writing there may need admin).
2. Temporarily remove the `HP Fc 90 Hz` lines on `L R` and `SL SR RL RR` (owner already said yes to this test).
3. Play a 40 Hz tone into one input pair at a time: Front (L R → backbox), Side (SL SR → front exciters), Rear (RL RR → rear exciters). Keep the level low at first; exciters will get bass during the test.
4. Owner answers per input: does the sub/shaker react — Yes / A little / No.
5. Restore config.txt from the backup. Confirm it matches the backup.
6. Record results in PLAN.md ("Confirmed on the cabinet") and decide the crossover design (which groups keep the cut, gentler cut where the amp needs bass).

How to play the tone: simplest is a small addition to `tools/CabSound.Probe` using NAudio (already referenced) that sends a sine to chosen channels of the 7.1 device. Check the Probe code first for anything reusable.

## After step B
- **C. Core changes (tests first):** calibration + offsets model, import that subtracts PinVol's "System" row, Sub hidden unless jack connected, switch-over removes the fixed `Preamp: -5 dB`, safe file writer (temp + rename), own data file next to the exe.
- **D. Minimal tray app** that replaces PinVol. See PLAN.md.

## Things to watch
- Current code vs plan: `CabSoundIncludeFile.Build` always writes a SUB line, and `EqApoConfigSwitcher` only swaps the Include line (leaves the -5 dB). Both change in step C.
- `SystemVolume` uses the Windows default device; plan says target the USB card by name/ID.
- Key/joystick handlers must only queue work (hook thread).
- Commit after each green step.
