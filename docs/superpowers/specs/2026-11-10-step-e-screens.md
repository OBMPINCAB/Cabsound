# Step E — app screens (Now Playing + Tables + Calibration)

Status: **spec, owner answers in (2026-11-10); awaiting owner review.** Builds on PLAN.md "Screens"
1–2 and step D (tray app, PinVol keys, global/night levels, fixed headroom).

## Goal
A window (opened from the tray) to see and change levels with mouse/keyboard, so nothing has to be
done blind with cabinet buttons: the running table's levels, global/night levels, the cabinet
calibration, and the full table list.

## Done when
- Tray → "Open CabSound" (and double-click the tray icon) opens the window on the **desktop monitor**;
  closing it keeps CabSound running.
- Now Playing shows the running table and follows table changes within 2 s.
- Moving a slider changes the sound at once and is saved (same rules as buttons: include 300 ms, data 2 s).
- Cabinet buttons and the window stay in sync (press a button → slider moves, night mode switch flips).
- Tables: search 171+ tables instantly; edit, reset, copy levels to other tables.
- Calibration: change backbox / front / rear calibration and hear it at once.

## Not in E
Settings screen (volume step stays in the tray menu), on-screen display settings, Controls (G),
wizard (H), Sound Setup / crossover (I), mute.

## Screens
### 1. Now Playing
- Table name (big), source (VPX / FP / Popper / System).
- Sliders: **Table volume** 0–100 · **Backbox** · **Front exciters** (SL SR, near the player) ·
  **Rear exciters** (RL RR), each -cut..+boost dB (now -10..+3), showing the offset and the level
  actually written (calibration + offset − headroom).
- Limit warning (orange) at a limit; "beyond limit" badge for tables past it (e.g. imported +6).
- **Night mode** switch · **Global volume** and **Night volume** sliders 0–100 (Windows volume =
  table × active level).
- Buttons: **Reset this table** (0 offsets, System volume) · **Undo** (last window change).

### 2. Tables
- Search box (matches anywhere in the name, ignores "VP."/"FP." prefixes), result count.
- List: name, volume, backbox, front, rear; values ≠ 0 highlighted; sort by name.
- Select one → same sliders as Now Playing (edits that table even if it isn't running).
- **Copy levels to…**: pick tables (multi-select) → confirm → done. **Reset selected** with confirm.

### 3. Calibration (panel/tab)
- Sliders for the cabinet calibration: Backbox / Front / Rear (dB, -30..+10), shown with the headroom
  that results (max calibration + boost limit) and the levels written for the running table.
- Short help text: "Balance the cabinet on the amp knobs first; use this for the rest. The loudest
  group sets the headroom for all."
- Changing it rewrites the include at once and saves (2 s), like the other sliders.

## Architecture
- WPF `MainWindow` (Fluent dark, `ThemeMode="Dark"`), opened/closed from the tray; one instance;
  opens on the primary (desktop) monitor, normal size, remembers nothing yet.
- **The engine thread stays the only writer.** The window never touches the engine directly:
  - Engine → UI: after each queued change the engine thread publishes an immutable `EngineState`
    (current table + its levels, applied levels, limits, global/night levels, night mode, calibration)
    which the window shows via the dispatcher.
  - UI → engine: slider/button actions are queued like key presses (`Workers.Run(...)`).
- **Core additions (TDD):**
  - `CabSoundEngine.SetLevels(string table, TableLevel levels, long now)` — slider edits for any table.
  - `CabSoundEngine.Reset(string table, long now)`, `CopyLevels(string from, IEnumerable<string> to, long now)`.
  - `CabSoundEngine.SetGlobal(int)`, `SetNight(int)`, `SetNightMode(bool)` (same rules as the keys).
  - `CabSoundEngine.SetCalibration(GroupLevels, long now)`.
  - `CabSoundEngine.State` → `EngineState` record for the UI.
  - `TableSearch.Filter(IEnumerable<TableLevel>, string text)` — prefix-insensitive, case-insensitive.
  - Undo: `CabSoundEngine.Undo(long now)` — one level of undo for the last window change.
- Slider drags: a change per tick is fine (include writes are already grouped by WriteScheduler).

## Testing
- Core: TDD for every addition above.
- App: cabinet/PC check list under "Done when".

## Owner answers (2026-11-10)
1. Exciter labels: Front = SL SR (near the player), Rear = RL RR — voice check.
2. Volume step: stays in the tray until the Settings screen.
3. Night mode: switch + Global and Night sliders on Now Playing.
4. Calibration: editable in E (Calibration panel).
5. Window: desktop monitor.
