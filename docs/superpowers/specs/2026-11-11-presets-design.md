# Presets — design (2026-11-11)

Approved by the owner in chat on 2026-11-11 (questions 1–4 + the design summary + the amp guide).

## Goal
Tuning 168 tables one by one is too much work. Six presets cover all tables; a table follows its preset
and can have its own adjustment on top. One action puts many (or all) tables on a preset.

## Decisions (owner)
- **Linked:** a table follows its preset. Changing a preset changes every table on it.
- **Range:** preset + table adjustment together = −10 … +6 dB per group. Step 1 dB, held button repeats.
- **A preset holds:** name, Backbox dB, Front exciters dB, Rear exciters dB, backbox low cut, exciter low cut.
  Not in a preset: table volume, 250 Hz dip, jack swap.
- **Start:** preset 1 "Default" = levels 0 + today's cabinet low cuts; presets 2–6 are copies named
  "Preset 2" … "Preset 6". All tables start on Default. The owner renames and tunes them.
- **Six presets, fixed number.** No automatic sorting of tables into presets.
- **Amp re-balance guide** is part of this work (see below).

## How a level is made
`written = calibration + preset + table adjustment − headroom`
- A preset level and a table adjustment can each be set from −10 to +6.
- `preset + table adjustment` is limited to −10 … +6 (cut limit 10 as today, boost limit 6).
  When the sum hits a limit the value shows orange (as today's limit warning) and the written level stops there;
  the stored table adjustment is not changed, so going back to another preset restores it.
- Headroom stays fixed = highest calibration + boost limit. Boost limit goes 3 → 6, so everything gets
  3 dB quieter once. The owner re-balances on the amp (guide below).
- Low cut written for a group: the table's own cut, else the preset's cut.

## Data (CabSound.json)
- New `Presets`: list of 6 `{ Name, BackboxDb, FrontDb, RearDb, BackboxCut, ExciterCut }`.
  Cut values as today's cabinet choices: null = two 90 Hz cuts (original), 0 = off, else Hz
  (150 / 120 / 90 / 60 / 50 / 40).
- Table row: new `Preset` (0–5, default 0). `BackglassDb / FrontDb / RearDb` keep their names and now mean
  "the table's own adjustment". `BackboxLowCut / ExciterLowCut`: null now means "the preset's cut".
- `SsfBoostLimitDb`: 3 → 6 on migration.
- **Migration (once, when `Presets` is missing):** preset 1 gets the cabinet's current low cuts
  (`LowCutChoices.Cabinet` for both groups); 2–6 copy it; every table gets `Preset = 0`. Table levels are kept
  as they are. A backup of CabSound.json is written to `App\backups` first.
- After migration `SoundSettings.LowCut / BackboxCut / ExciterCut` are no longer read (kept in the file, ignored).
- Hand-edited or damaged data: fewer than 6 presets → filled up with copies of preset 1; a table's `Preset`
  outside 0–5 → 0.

## CabSound window
- **Presets tab (new):** six presets side by side. Per preset: name box, three level sliders (−10 … +6),
  two low-cut lists (the cabinet choices), "used by N tables", "Copy from…" (another preset). Changes apply at once
  to the running table if it is on that preset. Undo as on the other tabs. First exciter cut under 60 Hz shows the
  one-time rattle warning.
- **Tables tab:** new Preset column; preset picker in the editor. With one or more tables selected:
  "Put on preset…" → pick a preset, tick box "Also clear the tables' own adjustments" (levels 0, own low cuts
  removed; volume kept). New "Select all" button. This is the owner's "set all to default". One Undo step.
- **Now Playing:** preset picker; each level shows the sum, e.g. "preset +2, table +1 = +3 dB"
  (`LowCutChoices.LevelSum`); low-cut pickers say "Preset's cut (60 Hz)".
- **Sound tab:** the two cabinet low-cut lists are removed (they live in the presets). A line says so.
  New button "Re-balance the amp…" (guide below).

## On the cabinet (on-screen menu)
- New row "Preset" on the main page (11 rows): magnas step through the six, shown by name; heard at once; saved.
- The level rows keep changing the table's own adjustment and show the sum.
- Reset (two presses, as today): clears the table's own adjustments and own low cuts and keeps its preset.
  Volume as today (back to the System volume).
- Preset values are changed in the window only (not in the menu) in this version.

## Amp re-balance guide
A plain window with numbered steps (text only, no sounds; the calibration wizard will later add meter readings).
Opened from the Sound tab, and offered once after the update that changes the boost limit ("Everything is 3 dB
quieter now. Re-balance the amp?").
The amp's knobs, left to right (owner, 2026-11-11), with the name the guide uses:
Master · Speaker (backbox) · Back volume (rear exciters) · Front volume (front exciters) · Shaker volume ·
Shaker freq · Sub volume · Sub freq.
1. Start a table you know well. In CabSound: preset Default, the table's own adjustments 0, table volume 100.
2. **Master:** leave it where it is (or at its usual mark). It moves everything together; use it last, only if
   the whole cabinet is too quiet or too loud after the other steps.
3. **Speaker (backbox):** voices and music as loud as you ever want them.
4. **Front volume (front exciters):** flippers and slingshots sound right against the backbox.
5. **Back volume (rear exciters):** bumpers and the top of the playfield match the front; a ball rolling up the
   playfield should not get louder or quieter.
6. **Sub volume**, then **Shaker volume:** full but no rattle. Leave **Sub freq** and **Shaker freq** alone unless
   the sub sounds boomy (turn Sub freq down) or the shaker buzzes instead of thumps (turn Shaker freq down).
   Remember: a lower low cut in the preset gives sub and shaker more.
7. Check two more tables (one quiet, one loud). Fix differences with table volume, not the amp.
8. Rule of thumb, shown at the end with the cabinet's own numbers: if a group's calibration is far below the
   others (today: backbox −12, exciters +10), turn that knob down on the amp (here: Speaker) and raise the
   calibration to match by ear, so CabSound cuts less in software (less noise). If most tables sit at −10 or +6 on
   one group, fix it on that group's knob instead.

## Core units (test-first)
- `Preset` record + `Presets` helpers: defaults, fill-up, copy.
- `PresetLevels`: the sum with limits (level per group, low cut per group) from calibration, preset, table.
- `CabSoundDataFile`: load/save `Presets` and `Preset`; migration.
- `CabSoundEngine`: `SetPreset(table, index)`, `SetPresetValue(index, …)`, `RenamePreset`, `CopyPreset`,
  `PutOnPreset(tables, index, clearOwn)`; undo points; rewrite CabSound.txt only when the running table is affected.
- `EqApoFile.Build` takes the resolved levels and cuts (no cabinet low-cut lookup any more).
- `OverlayMenu`: the Preset row.
- `AmpGuide`: the step texts, including the numbers in step 6 (so the wording is tested, the window is thin).

## Tests
Sum and limits (incl. orange state, stored adjustment untouched); cut resolution; migration from today's file
(cabinet cuts land in preset 1, tables on 0, boost limit 6, backup written); damaged data; save/load round trip;
engine: switching a table's preset rewrites the file, changing a preset rewrites it only if the running table uses
it, bulk assign with and without clearing, one Undo step, Reset keeps the preset; menu row steps and wraps;
guide text with the cabinet's numbers.

## Cabinet checks (owner)
1. After the update: same sound character on two or three tables, only ~3 dB quieter; backup in `App\backups`.
2. Amp guide offered once; follow it.
3. Presets tab: rename, change a level → heard on a running table that is on that preset.
4. Tables tab: Select all → Put on preset with "clear" → all tables follow; Undo brings everything back.
5. Menu: Preset row steps through six names, sound changes at once, 11 rows fit the box, kept after restart.
6. A table with its own low cut keeps it when its preset changes.

## Out of scope
Calibration wizard, troubleshooting screen (own specs, next), editing preset values from the cabinet menu,
more than six presets, presets holding table volume.
