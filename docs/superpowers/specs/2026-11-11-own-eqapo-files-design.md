# CabSound owns its Equalizer APO files — design (2026-11-11)

Approved in chat by the owner on 2026-11-11. First step of the order in PLAN.md "Decisions".

## Goal
- CabSound writes all of its Equalizer APO content itself. `config.txt` holds one Include line.
- Nobody needs the Equalizer APO editor or hand edits any more.
- Each table can have its own low cut (crossover), next to its own levels.
- Done means: after take-over the cabinet sounds the same as before, every table still gets its
  levels, and the old `config.txt` is kept as a backup.

## Not in this step
Phone-meter wizard, presets and preset button, Ask Claude, night-mode EQ, per-channel (L/R) levels.

## Files
- `config.txt` (managed), exactly:
  ```
  # Managed by CabSound -- do not edit (change sound settings in CabSound)
  Include: CabSound.txt
  ```
- `CabSound.txt`: the one file CabSound writes, on every table change and level/low-cut change.
  Fixed order: filters → levels → jack swap. Example (Original low cut, swap on):
  ```
  # Updated by CabSound Automatically -- do not edit
  Stage: post-mix
  Channel: L R
  Filter: ON HP Fc 90 Hz
  Filter: ON HP Fc 90 Hz
  Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0
  Preamp: -20 dB
  Channel: SL SR
  Filter: ON HP Fc 90 Hz
  Filter: ON HP Fc 90 Hz
  Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0
  Preamp: 0 dB
  Channel: RL RR
  Filter: ON HP Fc 90 Hz
  Filter: ON HP Fc 90 Hz
  Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0
  Preamp: 0 dB
  Channel: all
  Copy: SL=RL SR=RR RL=SL RR=SR
  ```
- `CabSoundSSF.txt` is no longer written or included (left on disk, harmless).
- The `Channel: SUB` lines are written only when "C/SUB jack connected" is on (as today).

## Cabinet settings (CabSound.json, new `Sound` section)
- `LowCut`: `Original` or `Gentle`. Starts on Original.
  - Original: backbox 90 Hz ×2, exciters 90 Hz ×2 (what config.txt has today).
  - Gentle: backbox 40 Hz ×1, exciters 60 Hz ×1. Starting guesses until the bass sweep is run.
- `Dip250`: true = `PK Fc 250 Hz Gain -2 dB Q 1.0` on backbox and exciters. Carried over, on.
- `JacksSwapped`: true = write the Side/Rear `Copy:` line last. Replaces the hand-written line.
- Old CabSound.json files without `Sound` load as Original / dip on / swap off, then take-over sets
  them from the config.txt it finds.

## Per table (TableLevel, two new fields)
- `BackboxLowCut`, `ExciterLowCut`: Cabinet default / Off / 40 / 60 / 90 / 120 Hz.
  Stored as `int?`: null = cabinet default, 0 = off, else Hz. Old rows load as null.
- A per-table choice writes one cut at that frequency (one `HP` line); Off writes none.
  Cabinet default writes what the cabinet setting says (Original = two lines).
- Exciter low cut applies to front and rear exciters alike.
- Balance needs no new data: the three per-table levels are the balance.
- Copy table levels, Reset and Undo treat the two fields like the levels (copied, reset to default, undone).

## Where it is changed
- Window, Now Playing and Tables: two pickers (Backbox low cut, Exciter low cut).
- Window, new **Sound** tab: Low cut Original/Gentle, 250 Hz dip, Jacks swapped.
- Cabinet on-screen menu: two new rows, Backbox low cut and Exciter low cut (magnas step through the list).
- First time an exciter low cut is set to Off or below 60 Hz: a one-time rattle warning (window:
  message; menu: the row shows the warning text until the next press).

## Take-over
- "Ours" = `config.txt` is exactly the managed text above.
- If it is not ours at start-up:
  1. Read it (`ConfigReader`): low cuts per group, 250 Hz dip, jack swap (a `Copy:` line that
     assigns SL/SR from RL/RR), which Include is active, and every line not understood.
  2. Show a preview window: the file found, what is carried over, what is dropped (e.g. the dead
     SUB block, PinVol's Include and fixed Preamp), and the lines not understood. OK / Cancel.
     Cancel = CabSound exits without changing anything.
  3. On OK: back up `config.txt`, save the settings, write `CabSound.txt`, then write the managed
     `config.txt` (in that order, so the Include never points at a missing file).
- Low cuts that match neither Original nor Gentle are listed as "not understood"; CabSound then
  starts on Original and says so in the preview.
- This also covers "something else changed config.txt while CabSound was off or running": the
  next start shows the preview again instead of overwriting silently.

## Back to PinVol: removed (owner 2026-11-11)
- The tray item "Back to PinVol" and `SwitchOver.RollBack` are removed; the owner goes back by hand if needed.
- The take-over backup of `config.txt` is still made and kept in `backups` (its path is shown in the
  preview and logged), so going back by hand = copy that file back and start PinVol.
- "Start with Windows" keeps working as it does now (PinVol's parked shortcut stays in `backups\startup`).

## Code (Core unless noted; tests first)
- `SoundSettings` record + `LowCutMode` enum; `CabSoundData.Sound`.
- `TableLevel`: `BackboxLowCut`, `ExciterLowCut`.
- `EqApoFile.Build(table, calibration, sound, subConnected, boostLimit)`: replaces
  `CabSoundIncludeFile.Build`. `AppliedLevels` and `Headroom` stay as they are.
- `ConfigReader.Read(text)` → `FoundConfig(Sound, Owner, NotUnderstood, Dropped)`.
- `ManagedConfig`: the managed text and `IsOurs(text)`.
- `SwitchOver`: take-over as above; `RollBack` and `EqApoConfigSwitcher` are removed (with the tray item).
- `CabSoundEngine`: `SetLowCut(table, group, value)`, `SetSound(settings)`; both schedule the file write.
- `OverlayMenu`: the two rows. App: pickers, Sound tab, preview window, `Paths.Include` → `CabSound.txt`.

## Tests
- `EqApoFile`: exact text for Original, Gentle, each per-table choice incl. Off, dip on/off, swap
  on/off, sub on/off; order is always filters → levels → swap.
- `ConfigReader`: the real config.txt of 2026-11-10 20:35 and the older PinVol one (both stored as
  test data) give the expected settings, dropped lines and "not understood" list; a config with odd
  low cuts falls back to Original with the lines listed.
- `SwitchOver`: take-over writes both files and the backup; second start does nothing.
- Engine: low-cut change writes the file and is saved, copied, reset and undone with the levels.
- Old CabSound.json (no `Sound`, no low-cut fields) loads with defaults.

## Cabinet checks (owner)
1. Preview shows the current config.txt correctly; OK takes over; backup is in `backups`.
2. Same loudness and sound as before on two or three tables.
3. Probe `voice` check: each channel in the right place with "Jacks swapped" as detected.
4. Low cut per table changes the sound (shaker/sub) and is remembered after restart.
5. Gentle toggle: more sub/shaker, listen for exciter rattle.
6. The backup in `backups` is the config.txt from before take-over.

## Risks
- `Stage: post-mix` now also covers the filters; today they run in config.txt's default stage.
  Expected to be the same for a playback device; cabinet check 2 confirms it.
- Rewriting the filters on every level press makes Equalizer APO rebuild them; a click on change
  is possible. If heard: split into a filter file and a level file (same order, two Includes).
