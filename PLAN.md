# CabSound — plan (PinVol replacement + Equalizer APO front end)

## Context
- Cabinet: 7.1 USB card → Cleveland Software Design SSF amp: backbox (L R), 4 exciters (SL SR RL RR). Amp makes sub + bass shaker from its inputs. PinVol + Equalizer APO today.
- Problems found: SSF levels ~20 dB off (most of the 171 PinVol rows pinned at -10/+10/+10, the limit), clipping risk (+10 dB boost vs -5 dB headroom), PinVol hotkeys use Ctrl (= magna save in VPX) and F9/F8 (= Start/Credit in VPX/Popper).
- Goal: one modern app that keeps PinVol's per-table behavior and also handles setup/calibration in Equalizer APO, with a seamless switch-over.

## Status
- Done: build steps 1–3 (Core, Platform, Probe), A (Git), B (bass routing test), C (Core changes). 120 tests pass. I can build and run tests here; only looking at the cabinet and listening need the owner.
- `src/CabSound.Core`: PinVol import, table keys, `VolumeBook`, `CabSoundIncludeFile` (headroom), `EqApoConfigSwitcher`, bindings/gestures, conflict checker, `ButtonTwins`, control layouts, overlay menu state, menu keys.
- `src/CabSound.Platform`: `TableWatcher`, `JoystickReader`, `KeyboardWatcher`, `SystemVolume`, `KeySender`, `PopperControls`.
- Next: build order step D below.
- **2026-11-11:** "CabSound owns its Equalizer APO files" built on `step-f/menu` (358 tests), awaiting cabinet checks (HANDOFF.md). Spec/plan: `docs/superpowers/*/2026-11-11-own-eqapo-files*`.

- **2026-11-11 (later): sound-card driver changed** (C-Media vendor driver; card renamed, new ID). Built: start-up
  asks for the card when the saved one is gone; driver remembered, "run the voice check" message when it changes
  (385 tests). Plan changes from this:
  - **Moved up, before the calibration wizard:** voice channel check inside the app (Sound tab, next to the jack-swap
    box; still to design: where the spoken clips come from) and a sound-card picker on the Sound tab (**built**,
    388 tests, awaiting publish + cabinet check). Was part of step I.
  - **Calibration wizard waits** until the driver is settled (vendor driver may have other output levels / its own mixer).
  - **No front end for the C-Media panel.** Its correct settings are recorded in CLAUDE.md; the "Tune with Claude"
    report includes the driver name and version.

## Tech
- .NET 10, **WPF with built-in Fluent theme** (dark by default, no extra packages).
- Core logic in `CabSound.Core` (TDD, tests first). Windows-only pieces in `CabSound.Platform`. UI in `CabSound.App`.
- Runs as a tray app, starts with Windows. Single `.exe` via `dotnet publish`.

## Confirmed on the cabinet (Probe runs)
- Table detection works (`VP.Monster Bash (Williams 1998) LW`). PinOne = joystick 0, 32 buttons; every physical button sends key + joystick button (handled by `ButtonTwins`).
- Menu keys held back from VPX successfully; VPX pause (P) works; overlay shows over the playfield.
- Wiring: card Front / Side / Rear → amp (Speaker / Front / Back inputs). **C/SUB jack unused**: amp makes sub + shaker from its inputs (own frequency + volume knobs). The `Channel: SUB` lines in config.txt do nothing; the 90 Hz high-pass on all six wired channels may starve the sub/shaker.
- **Bass routing test (step B, 2026-11-10):** 40 Hz tone per input, 90 Hz high-pass off (config.txt backed up, restored afterwards, hash-verified). `CabSound.Probe tone backbox|front|rear [s] [dBFS] [Hz]`.
  - Backbox (L R → Speaker input) → **sub only**. Nothing at -30 dBFS, sub reacted at -20 dBFS; shaker no.
  - Front exciters (SL SR) → **shaker only** (at -30 dBFS).
  - Rear exciters (RL RR) → **shaker only** (at -30 dBFS).
- **Channel check (step D, 2026-11-10, spoken voice per channel):** SL / SR = front-left / front-right, RL / RR = rear-left / rear-right. The rear pair was L/R swapped in the wiring; owner fixed it. Earlier tone/chime runs by ear were contradictory (the playfield rings) — use the voice check.
- **VPX surround mode:** was `Sound3D = 4` ("7.1 Surround, front is rear") → flippers on rear exciters, top-of-playfield sounds on front exciters. Changed by owner to `5` ("7.1 Surround Sound Feedback (enhanced)"); flippers, exciters and backbox now correct. Backup: `App\backups\VPinballX.ini.20261110-125007.bak`.
  - Why the backbox needed 10 dB more: PinVol's include puts backbox at -10 dB and exciters at +10 dB, a 20 dB gap before the amp.
  - Meaning: the 90 Hz cut on L R starves the **sub**; the 90 Hz cut on the exciters starves the **shaker**. Crossover design: see "Bass routing result" below.

## Levels model: cabinet calibration + per-table offsets
- **Cabinet calibration:** one global trim per group (Backbox / Front / Rear), set once; the amp knobs do most of the work.
- **Per-table levels:** offsets on top of the calibration, -10 to +3 (`SsfLimitDb` cut, `SsfBoostLimitDb` boost; owner 2026-11-10: each dB of boost costs a dB of loudness for the whole cabinet).
- **Import:** PinVol's "System" row becomes the calibration; it is subtracted from every table, so most tables become 0 / 0 / 0. New tables start at 0 / 0 / 0.
- Why: the 171 identical rows are one cabinet-wide correction, not per-table tuning. Per-table sliders get their full range back; recalibrating is one change.

## Sound engine
- Table volume → Windows master volume (Core Audio), the same approach PinVol uses. **Target the USB card by name/ID** (chosen in Settings), not "default device".
- Calibration + per-table levels + low cuts → `CabSound.txt`, the one file CabSound writes (2026-11-11; was `CabSoundSSF.txt`). `config.txt` only includes it.
- **Headroom lives in one place: the include file.** Fixed headroom: all groups are lowered by the largest boost any table could reach (calibration + SSF limit), so changing one group never moves the others (2026-11-10: auto headroom made raising the exciters sound quieter).
- **Switch-over (replaced 2026-11-11 by the take-over preview; no more Back to PinVol):** config.txt include changes `PinVolSSF.txt` → `CabSoundSSF.txt` **and the fixed `Preamp: -5 dB` is removed** (otherwise the cabinet gets ~10 dB quieter). Backup kept; one click back to PinVol. Wizard includes a "turn the amp up once" step.
- **Sub:** not in the first version (jack not connected). Code stays, hidden behind the "C/SUB jack connected" setting; no SUB line written unless it is on. The dead `Channel: SUB` block is dropped when CabSound takes over config.txt.

## Robustness rules
- **Safe file writes:** write to a temp file, then rename; group rapid presses into one write (Equalizer APO reloads the file while it changes).
- **Fast key handling:** hook and joystick handlers only queue work; no file or UI work on the hook thread (else Windows drops the hook and flippers can lag).
- **Live files:** config.txt changed only with a backup and the owner's OK. PinVol's files are read-only for CabSound.

## Controls (final)
- **Now (owner 2026-11-10): PinVol's own keys** (`ControlLayouts.PinVolKeys`, keyboard hook; PinOne sends them): VolumeUp/Down table vol, F4/F5 backbox, Ctrl+I/G front, Ctrl+F4/F5 rear, Ctrl+F9/F8 global, Ctrl+Enter night mode (Ctrl = magna save). Volume keys held back from Windows. Customize later on the Controls screen.
- Joystick layout 1 (for step G): btn 20/21 table vol, 19/16 backbox, 17/18 front exciters. Layout 2 (switch in app): 20/21 adjust selected, 19 next group (Table → Backbox → Front exciters → Rear exciters).
- **Magna + Vol Up = menu** (flippers move, magnas change, Start or Vol Up closes, 15 s idle closes; changes always kept; table paused, menu keys held back).
- Both layouts: hold Vol Down 2 s = night mode.
- **Later (Controls screen):** rebindable actions; binding types = key, key combo, joystick button, two-button chord, hold. "Press to assign" capture. Conflict checker reads VPX keys (`VPinballX.ini`) and Popper controls (`PUPDatabase.db`) and warns if a binding is also a flipper, magna save, Start, Exit, etc.
- Keys are observed, not blocked, except menu keys while the menu is open.

## Quick pop-up (PinVol style)
- Settings: display style = Quick pop-up / Full menu / Both (default Both: single presses show the pop-up, hold Vol Up opens the menu).
- Pop-up: table name, group, value + level bar, limit colour, night-mode icon; fades after ~2 s; game keeps running (no pause, no keys held back).
- Never takes focus: WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW, shown without activating (apply to the full menu window too).
- Hold-to-repeat (~0.4 s, then every 0.1 s) on every key and Ctrl combo, Volume Up/Down included.
- Changes apply instantly and auto-save per table.

## On-screen display settings
- Rotation 0/90/180/270, position presets (near lockdown bar / middle / near backbox, follows rotation) + nudge, size, monitor, semi-transparent. Live preview; adjustable from the cabinet menu too.

## Screens
1. **Now Playing:** current table, big sliders for Table / Backbox / Front / Rear, limit warning, night mode toggle.
2. **Tables:** searchable list; edit or reset levels; copy one table's levels to others.
3. **Controls:** bindings, press-to-assign, conflict warnings, live "button test".
4. **Sound Setup** (Equalizer APO front end): see below.
5. **Settings:** on-screen display, sound device, SSF limit (default ±10), C/SUB jack connected, startup.
6. **First-run wizard:** finds PinVol → imports tables, levels, settings → check buttons → amp-up step → turns PinVol off at startup → done. Every step can be undone.

## Sound Setup
- **Bass routing test + analysis (done early, step B):** backs up config.txt, temporarily removes the high-pass, plays a 40 Hz tone per input (Backbox, Front, Back); owner answers Yes / A little / No. Bass sweep per group for rattles. Analysis in plain words + recommended settings (which groups keep the cut, gentler cut where the amp needs bass, amp knob positions). One-click apply with backup; config restored automatically after the test; results saved.
- Channel test, pink-noise level matching with phone meter (sets the cabinet calibration), crossovers, exciter buzz finder.
- **Troubleshooting screen (owner asked 2026-11-11; not built, comes with the calibration wizard):** the Probe's
  checks inside CabSound, in plain words. (1) "Where does each channel play?" = the voice check, one speaker at a time.
  (2) "What does this table send?" = live level per channel (Probe `listen`), e.g. flippers must show on Front
  exciters. (3) Guided "flippers heard front and rear": checks VPX `Sound3D = 5`, jack swap, driver DSP off, then
  the single-exciter clack test; if routing is right it says so (the low part of a flipper travels through the
  cabinet) and offers the remedies: exciter low cut 120 / 150 Hz, Rear exciters down, amp shaker knob. (4) Buzz finder.
- **Bass routing result (decide with owner before step I):** sub is fed only by L R, shaker only by the exciter channels. Any cut in Equalizer APO reaches the amp's sub/shaker too, so it trades exciter/backbox protection for sub/shaker bass. Open questions: does the amp already filter bass out of its backbox/exciter outputs (then the APO cuts can be lowered or removed)? Candidate: L R single gentle cut ~40 Hz (or none); exciters one cut ~50–60 Hz instead of two at 90 Hz. Check by ear/for rattles with the bass sweep.
- **Keep exciter protection:** the existing low cut on exciters stays whatever the table level (adjusted by the bass routing result).

## Equalizer APO as invisible engine (one app for the owner)
- Don't rebuild the APO engine (system audio plug-in, high risk, no gain). CabSound is the only UI; Equalizer APO's Editor is never needed.
- **Install check:** detect Equalizer APO installed and active on the USB 7.1 card; if not, one "Fix" button opens its Configurator.
- **Health check at startup:** warn if a Windows update switched the APO off (today this fails silently).
- **CabSound owns config.txt:** writes all of it, always with a backup.
- **Safe-mode button:** restore last known-good config.txt in one press (also from cabinet buttons).
- To verify on the PC first: whether the Configurator can be driven from the command line, and where the registry shows the APO is active per device.

## Cabinet-specific EQ features (later)
- **Night mode in the EQ:** cut deep bass/shaker and lower exciters, not just volume.
- **EQ presets:** 2–3 named presets (e.g. "less bass", "more exciter punch") assignable to a table; switch on table launch. Decide after living with the app.
- Dropped: delay alignment (backbox and exciters play different sounds), bundled installer (only if the app is ever shared).

## Tune with Claude
- "Export tuning report" button: saves config.txt, amp test results, levels, notes on what you hear, and copies a ready-made question to paste/attach in a Claude chat. No API key.

## Build order (each step tested before the next)
- ~~1–3. Tests, Core, Platform + Probe~~ — done.
- ~~A. Housekeeping:~~ done (Git, first commit).
- ~~B. Bass routing test~~ done: backbox → sub, exciters → shaker. Crossover choice still open (see Sound Setup).
- ~~C. Core changes~~ done: calibration + offsets model, import that subtracts "System", Sub hidden unless jack connected, switch-over removes the fixed -5 dB, safe file writer, own data file. Import keeps exact offsets even beyond the limit (owner choice); buttons only move them back toward it. Data file = `CabSound.json` (JSON). Not yet: grouping rapid presses into one write (App, step D).
- **D. Minimal tray app = PinVol replacement:** table detection, Layout 1 buttons, quick pop-up, auto-save, device by name, Equalizer APO install/health check, switch-over + roll back. Cabinet check, then PinVol off.
- ~~E. App screens~~ done (2026-11-10, owner-checked): window from the tray with Now Playing (levels, night mode, global/night), Tables (search, edit, copy, reset), Calibration. Undo = last window gesture only. Branch `step-e/screens`.
- **F. Full on-screen menu** + display settings (rotation, position, size, opacity, monitor). Code done + reviewed (branch `step-f/menu`, 320 tests); awaiting owner cabinet checks (HANDOFF.md).
- **G. Controls screen:** press-to-assign, conflict warnings.
- ~~H. First-run wizard~~ dropped by the owner 2026-11-13 (CabSound is already set up on the cabinet).
- **Order from 2026-11-13 (owner):** housekeeping → J → G → I.
- **I. Sound Setup:** level matching (sets calibration), crossovers, buzz finder — needs a quiet room. Then full config.txt ownership + safe mode, night-mode EQ.
- **J. Tune with Claude** report export. EQ presets if still wanted.

## Decisions
- **Presets built 2026-11-11** (spec `docs/superpowers/specs/2026-11-11-presets-design.md`, plan
  `docs/superpowers/plans/2026-11-11-presets.md`): six linked presets (levels + low cuts), table adjustment on top,
  range −10 … +6, "Put on preset…", Preset row in the menu, amp re-balance guide. Awaiting cabinet checks (HANDOFF.md).
  Order after this: calibration wizard (with the troubleshooting screen), each with its own spec.
- **Calibration wizard, 2026-11-12:** spec approved, plan written (`docs/superpowers/*/2026-11-12-calibration-wizard*`),
  **built 2026-11-12 (681 tests), not published, cabinet checks open (HANDOFF.md).** Includes the exciter limit check
  and a left/right check (report only). Then: in-app voice check (built 2026-11-12 as the speaker check, spec `2026-11-12-speaker-check-design.md`),
  troubleshooting screen.
- **Owner 2026-11-11 (review follow-up), build order:** config.txt fixes (done) → CabSound owns its Equalizer APO files → phone-meter calibration wizard → profiles/presets → per-table preset button.
  - Levels = calibration (measured) + profile (taste) + table offset − headroom.
  - "Forward / balance" is **adjustable per table** (Backbox ↔ Playfield, Front ↔ Rear), not only a cabinet-wide choice.
  - Per table: preset + small offsets, **and the crossover (low cut) may differ per table**. So the per-table file CabSound writes must hold the low-cut filters as well as the levels (not a fixed cabinet-only filter file).
  - Meter app runs on an **Android** phone; readings are typed in.
  - Flipper sounds spread over front and rear exciters: not solved, parked; owner may try VPX 10.8.1 after the app is built.
- CabSound keeps its data (tables, settings, backups, test results) **next to the `.exe`**, PinVol style. So it must be installed in a writable folder (e.g. `C:\vPinball\CabSound`), not Program Files.

## Verification
- Every core step: `run-tests.bat` → `Failed: 0`.
- Cabinet checks per step: launch a table from Popper → correct table shown; press PinOne buttons mid-game → levels change, no flipper/magna/start side effects, no input lag; restart → levels remembered; roll back to PinVol works; loudness after switch-over matches before (after the amp-up step).
