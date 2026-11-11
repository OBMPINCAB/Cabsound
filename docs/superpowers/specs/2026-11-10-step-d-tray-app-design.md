# Step D — minimal tray app (PinVol replacement): design

Date: 2026-11-10. Builds on PLAN.md (approved plan) and step C (Core model).

## Goal
A tray app that does PinVol's day-to-day job on the cabinet, so PinVol can be removed for good.
PinVol only matters during debugging: it is the source for a one-time import and the rollback
while CabSound is being tested. Once CabSound is debugged, PinVol goes away (and so does the rollback).

## Done when (cabinet check, from PLAN.md "Verification")
- Launch a table from Popper → its levels apply (Windows volume + SSF include).
- PinOne buttons mid-game change levels; no flipper/magna/Start side effects, no input lag.
- Restart CabSound → levels remembered.
- Loudness after switch-over matches PinVol (after turning the amp up once, ~5 dB).
- "Back to PinVol" restores the old setup (debug period only).

## Not in D
App screens (E), on-screen menu + hold gestures + night mode (F), Controls screen / rebinding (G),
wizard (H), Sound Setup (I). No keys held back from VPX. No reaction to Windows volume changed
by something else. No rear exciter buttons (PinOne has none).

## Decisions (owner)
- Vol Up/Down act **on press** with hold-to-repeat, like PinVol. Hold gestures come in step F.
- PinVol running at start → **ask, then close it** and take over.
- Startup → **tray toggle** "Start with Windows" (adds CabSound shortcut, moves PinVol's into backups).
- Imported offsets beyond ±10 kept exact (step C).

## Architecture
WPF app (.NET 10, built-in Fluent theme) with the WinForms `NotifyIcon` for the tray. No extra packages.

### CabSound.Core (pure, TDD)
- **`CabSoundEngine`** — the brain. Inputs: `TableChanged(key)`, `Action(CabAction)`, `Tick(now)`.
  Holds `CabSoundData` + `VolumeBook`. Talks to the outside through one small interface
  (`IEngineOutput`: `SetVolume(int)`, `WriteInclude(string)`, `SaveData(CabSoundData)`, `ShowPopup(PopupInfo)`),
  so tests use a fake. Layout 1 only (`ControlLayouts.PinVolStyle` without its hold bindings).
- **`RepeatTimer`** — press = one step now; held ≥ 400 ms = one step every 100 ms until release.
- **`WriteScheduler`** — groups changes: include written 300 ms after the last change,
  data file 2 s after the last change. Table change writes the include at once.
- **`PopupInfo`** — table name, group, value, at-limit flag (for the colour).
- **`PinVolSettingsImport`** — reads `OSDPos` / `OSDRotation` from PinVolSettings.ini into
  CabSound's display settings (added to `CabSoundData`).
- **`StartupPlan`** — given the Startup folder listing, says which shortcut to add/move (logic only).

### CabSound.Platform (Windows-only, checked with Probe)
- **`AudioDevice`** — finds the USB card by endpoint ID; if the ID is gone, by name
  ("USB Sound Device"); sets its master volume. Replaces `SystemVolume`'s default-device use.
- **`EqApoCheck`** — Equalizer APO installed (`HKLM\SOFTWARE\EqualizerAPO`) and active on the card
  (its CLSID `{EC1CC9CE-FAED-4822-828A-82A81A6F018F}` in the device's `FxProperties`).
- **`PinVolProcess`** — find / close / start PinVol.
- **`StartupFolder`** — create/move `.lnk` shortcuts.

### CabSound.App (thin)
- Tray icon + menu, pop-up window, start-up flow, wiring.
- One input thread polls the joystick (~50 Hz), feeds `GestureDetector`/`RepeatTimer`, and only
  **queues** actions for the engine. File writes happen off the input thread.

## Behaviour
- **Start:** load `CabSound.json` (next to the exe).
  - First run (no file): import PinVol tables (`PinVolImport`) + pop-up position/rotation from the
    PinVol folder (default `C:\Users\PINBALL\Desktop\PinVol-20251008`; folder picker if not found).
- **PinVol running:** prompt "Close PinVol and take over?"
  - Yes → back up config.txt, close PinVol, `EqApoConfigSwitcher.UseCabSound`, write include.
  - No → CabSound exits (both can't run: every press would change levels twice).
- **Equalizer APO missing / off on the card:** tray warning + "Fix" item (opens the Configurator).
  CabSound keeps running; levels won't apply until fixed.
- **Table change** (poll `TableWatcher` every 2 s): set the table's Windows volume, write include now.
- **Button press (Layout 1):** btn 20/21 table volume ±1, 19/16 backbox ±1 dB, 17/18 front exciters ±1 dB.
  Change on press, repeat while held, pop-up ~2 s (never takes focus: NOACTIVATE | TRANSPARENT | TOOLWINDOW),
  limit colour at the SSF limit. Writes grouped as above.
- **Tray menu:** current table + levels · Start with Windows (toggle) · Back to PinVol · Open data folder · Exit.
- **Back to PinVol (debug period only):** restore config.txt from the switch-over backup, put PinVol's
  startup shortcut back, start PinVol, exit CabSound.

## Errors
- Everything logged to `CabSound.log` next to the exe.
- Write failure → tray warning; retried on the next change. Input thread never throws.
- Device not found → tray warning; volume changes skipped, include still written.

## Testing
- TDD for every Core unit above (engine with fake output, repeat timing, write grouping, imports, startup plan).
- Platform pieces: a Probe command each (`device`, `eqapo`), run once on the cabinet.
- App: cabinet check list under "Done when".
