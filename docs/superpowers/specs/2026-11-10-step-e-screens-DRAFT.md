# Step E — app screens (Now Playing + Tables): DRAFT for owner review

Status: **draft, not approved.** Written while the owner was away; open questions at the end must be
answered before this becomes a spec. Builds on PLAN.md "Screens" 1–2 and step D.

## Goal
A window (opened from the tray) to see and change levels with mouse/keyboard, so nothing has to be
done blind with cabinet buttons: the running table's levels, all four exciter/backbox groups, and
the full table list.

## Done when
- Tray → "Open CabSound" (and double-click the tray icon) opens the window; closing it keeps CabSound running.
- Now Playing shows the running table and follows table changes within 2 s.
- Moving a slider changes the sound at once and is saved (same rules as buttons: include 300 ms, data 2 s).
- Cabinet buttons and the window stay in sync (press a button → slider moves).
- Tables: search 171+ tables instantly; edit, reset, copy levels to other tables.

## Not in E
Settings screen (5), on-screen display settings, Controls (G), wizard (H), Sound Setup (I).

## Screens
### 1. Now Playing
- Table name (big), source (VPX / FP / Popper / System).
- Sliders: **Table volume** 0–100 · **Backbox** · **Front exciters** · **Rear exciters**, each ±limit dB,
  showing the offset and the level actually written (calibration + offset after headroom).
- Limit warning (orange) when a slider is at the SSF limit; "beyond limit" badge for imported tables past it.
- Buttons: **Reset this table** (0 offsets, System volume) · **Undo** (last change).
- Rear exciters finally get a control here (no PinOne button for them).

### 2. Tables
- Search box (matches anywhere in the name, ignores "VP."/"FP." prefixes), result count.
- List: name, volume, backbox, front, rear; changed-from-0 values highlighted; sort by name or "last played".
- Select one → same sliders as Now Playing (edits that table even if it isn't running).
- **Copy levels to…**: pick tables (multi-select) → confirm → done. **Reset selected** with confirm.

## Architecture
- WPF `MainWindow` (Fluent dark, `ThemeMode="Dark"`), opened/closed from the tray; one instance.
- **The engine thread stays the only writer.** The window never touches the engine directly:
  - Engine → UI: after each queued change the engine thread publishes an immutable `EngineState`
    (current table + its levels, applied levels, limit) which the window shows via the dispatcher.
  - UI → engine: slider/button actions are queued like button presses (`Workers.Run(...)`).
- **Core additions (TDD):**
  - `CabSoundEngine.SetLevels(string table, TableLevel levels, long now)` — slider edits for any table.
  - `CabSoundEngine.Reset(string table, long now)`, `CopyLevels(string from, IEnumerable<string> to, long now)`.
  - `CabSoundEngine.State` → `EngineState` record for the UI.
  - `TableSearch.Filter(IEnumerable<TableLevel>, string text)` — prefix-insensitive, case-insensitive.
  - Undo: `CabSoundEngine.Undo(long now)` — one level of undo for the last window change.
- Slider drags: a change per tick is fine (include writes are already grouped by WriteScheduler).

## Testing
- Core: TDD for every addition above.
- App: cabinet/PC check list under "Done when".

## Open questions (owner)
1. **Exciter labels:** "Front"/"Rear" depend on the paused channel test (which pair is near the player).
   E shows whatever that test settles.
2. **Volume step setting:** you asked for it "in the app's settings". Move it from the tray into a small
   Settings tab now in E, or keep it in the tray until the full Settings screen (step 5)?
3. **Night mode toggle** on Now Playing (PLAN.md lists it) — include in E, or wait for step F where night
   mode itself is built?
4. **Calibration:** show/edit the cabinet calibration (the -10 / +10 / +10 from PinVol's System row) in E,
   or leave it for Sound Setup (step I)?
5. **Window size/place:** which monitor do you use for setup (desktop monitor vs. playfield/backglass)?
