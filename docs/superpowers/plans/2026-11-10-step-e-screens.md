# Step E — App Screens Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A CabSound window (from the tray) with Now Playing, Tables and Calibration tabs to see and change every level with mouse/keyboard.

**Architecture:** All decisions stay in `CabSound.Core` (TDD): new `CabSoundEngine` methods for window edits, an immutable `EngineState` snapshot, one-step undo, table search. The engine thread stays the only writer: the window queues work through `Workers.Run(...)` and receives `EngineState` via a `Workers.StateChanged` event marshalled to the dispatcher. `CabSound.App` only binds UI to that.

**Tech Stack:** .NET 10, WPF (built-in Fluent theme, `ThemeMode="Dark"`), xUnit. No new packages.

**Spec:** `docs/superpowers/specs/2026-11-10-step-e-screens.md` (read first), plus `PLAN.md`, `HANDOFF.md`.

## Global Constraints
- No new NuGet packages. Engine methods are called only on the engine thread (via `Workers.Run`).
- Level ranges: table/global/night volume 0..100; offsets -`SsfLimitDb`..+`SsfBoostLimitDb` (now -10..+3); calibration -30..+10 dB.
- Writes follow the existing rules: include 300 ms after the last SSF/calibration change (`WriteScheduler.IncludeChanged`), data 2 s after the last change (`DataChanged`); Windows volume applied at once for the running table.
- Window opens on the primary (desktop) monitor, centered, ~900×600; closing it hides it, CabSound keeps running; one instance.
- Labels: "Backbox", "Front exciters", "Rear exciters", "Table volume", "Global volume", "Night volume", "Night mode".
- Test command: `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`. Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Never change config.txt here (only the include file and CabSound.json, as today).

## Review Focus
1. Opening the window on a table imported beyond the limit (front +6) must not rewrite it to +3 just because the slider can't show +6 → nothing is written until the user moves something. (Task 1 `SetLevels_Unchanged_WritesNothing`; Task 6 suppresses ValueChanged while showing state.)
2. Editing a table that isn't running must not change the running sound → no `SetVolume`, include written for the *running* table only. (Task 1 `SetLevels_OtherTable_DoesNotTouchRunningSound`.)
3. Copying levels onto the running table must apply at once. (Task 1 `CopyLevels_ToRunningTable_AppliesNow`.)
4. Undo after the running table changed must restore the edited table without applying it to the new one. (Task 3 `Undo_AfterTableChange_RestoresEditedTable`.)
5. Calibration raised above 0 dB → written levels never above 0. (Task 2 `SetCalibration_NothingWrittenAboveZero`.)

---

### Task 1: Engine edits for any table (set, reset, copy)

**Files:**
- Modify: `src/CabSound.Core/VolumeBook.cs`, `src/CabSound.Core/CabSoundEngine.cs`
- Test: `tests/CabSound.Core.Tests/VolumeBookTests.cs`, `tests/CabSound.Core.Tests/CabSoundEngineWindowTests.cs` (new; reuse the `FakeOutput`/`Data()` pattern from `CabSoundEngineTests` — copy the small fake, don't make it shared)

**Interfaces:**
- Produces:
  - `TableLevel VolumeBook.Set(TableLevel t)` — stores as given (no clamping), returns it.
  - `void CabSoundEngine.SetLevels(TableLevel levels, long nowMs)` — the table is `levels.Name`.
  - `void CabSoundEngine.Reset(string table, long nowMs)` — Volume = System row volume (100 if none), BG/Rear/Front/Sub = 0, Volume2 kept.
  - `void CabSoundEngine.CopyLevels(string from, IEnumerable<string> to, long nowMs)` — copies Volume, BackglassDb, RearDb, FrontDb, SubDb; keeps each target's Name and Volume2; skips `from` itself.
- Rule for all three: if nothing changed → no calls at all. Else `DataChanged`; if the running table is affected → `ApplyVolume()` + `IncludeChanged`. No pop-up (window edits).

- [ ] **Step 1: Write the failing tests** (`CabSoundEngineWindowTests`, data like `CabSoundEngineTests.Data()`: calibration -10/10/10, tables System(100,…,0,0,0) and VP.A(43,…,2,0,-1), running VP.A, outputs cleared)
  - `SetLevels_RunningTable_AppliesVolumeAndWritesIncludeAfter300ms`: SetLevels(VP.A with Volume 50, FrontDb 1) → Volumes == [50]; Tick(299) no include; Tick(300) one include containing `"Channel: SL SR\r\nPreamp: -2 DB"` (front total 10+1 = 11, headroom 13).
  - `SetLevels_OtherTable_DoesNotTouchRunningSound`: SetLevels(new TableLevel("VP.B",30,66,1,1,1)), Tick(5000) → Volumes empty, includes have VP.A's levels (`"Channel: L R\r\nPreamp: -21 DB"`), Saves single with VP.B.
  - `SetLevels_Unchanged_WritesNothing`: SetLevels(engine.Current), Tick(5000) → `output.Calls == 0`.
  - `Reset_GivesSystemVolumeAndZeroOffsets`: Reset("VP.A") → Current == ("VP.A",100,66,0,0,0); Volumes == [100].
  - `CopyLevels_ToRunningTable_AppliesNow`: tables add VP.B(30,50,-3,1,0); CopyLevels("VP.B",["VP.A","VP.C"]) → Current == ("VP.A",30,66,-3,1,0); Volumes == [30]; Snapshot has VP.C(30, Volume2 = System's 66, -3,1,0).
  - VolumeBook: `Set_StoresBeyondLimitValuesAsGiven` (Set FrontDb 6 → Get returns 6).
- [ ] **Step 2: Run** `dotnet test tests\CabSound.Core.Tests` → FAIL (methods missing).
- [ ] **Step 3: Implement** the Interfaces above. A new table in CopyLevels starts from `VolumeBook.Get(name)` (System volume, Volume2) then gets the copied fields.
- [ ] **Step 4: Run tests** → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: engine edits for any table (set, reset, copy)`.

### Task 2: Global/night/calibration setters + headroom helper

**Files:**
- Modify: `src/CabSound.Core/CabSoundEngine.cs`, `src/CabSound.Core/CabSoundIncludeFile.cs`
- Test: `tests/CabSound.Core.Tests/CabSoundEngineWindowTests.cs`, `tests/CabSound.Core.Tests/CabSoundIncludeFileTests.cs`

**Interfaces:**
- Produces:
  - `int CabSoundIncludeFile.Headroom(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb)` — the value `AppliedLevels` subtracts (refactor `AppliedLevels` to use it).
  - `void CabSoundEngine.SetGlobal(int level, long nowMs)`, `SetNight(int level, long nowMs)` — clamp 0..100, apply volume if that level is the active one, `DataChanged`; no-op if unchanged.
  - `void CabSoundEngine.SetNightMode(bool on)` — no-op if unchanged, else as the key toggle but without pop-up.
  - `void CabSoundEngine.SetCalibration(GroupLevels calibration, long nowMs)` — clamp each group -30..+10, `IncludeChanged` + `DataChanged`; no-op if unchanged.

- [ ] **Step 1: Write the failing tests**
  - `Headroom_IsMaxCalibrationPlusBoost` (cal -10/10/10, boost 3 → 13; table front +6 beyond limit → 16).
  - `SetGlobal_InNightMode_ChangesGlobalWithoutTouchingVolume` (night on, SetGlobal(50) → no new SetVolume, Snapshot.GlobalVolume 50).
  - `SetNight_WhileNightModeOn_AppliesAtOnce` (Night 50, on, SetNight(40) → last volume 17 (43×0.40=17.2)).
  - `SetNightMode_SameValue_DoesNothing` (Calls == 0).
  - `SetCalibration_RewritesIncludeAndSaves` (SetCalibration(-5,10,10,0), Tick(2000) → include L R line `Preamp: -16 DB` for VP.A (BG 2−5−13), Saves.Single().Calibration == (-5,10,10,0)).
  - `SetCalibration_NothingWrittenAboveZero` (SetCalibration(10,10,10,0) → every `Preamp:` value in the include ≤ 0).
  - `SetCalibration_ClampsTo_Minus30_Plus10` ((-50,20,0,0) → (-30,10,0,0)).
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** the Interfaces. Reuse `ApplyVolume` / `ActiveGlobal`.
- [ ] **Step 4: Run tests** → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: engine setters for global, night, calibration`.

### Task 3: EngineState snapshot + one-step undo

**Files:**
- Create: `src/CabSound.Core/EngineState.cs`
- Modify: `src/CabSound.Core/CabSoundEngine.cs`, `src/CabSound.Core/VolumeBook.cs`
- Test: `tests/CabSound.Core.Tests/CabSoundEngineWindowTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record EngineState(string Table, TableLevel Levels, GroupLevels Applied, int HeadroomDb, GroupLevels Calibration, int CutLimitDb, int BoostLimitDb, int GlobalVolume, int NightVolume, bool NightMode, bool CanUndo, IReadOnlyList<TableLevel> Tables);` — `Applied` = `CabSoundIncludeFile.AppliedLevels` for the running table; `Tables` = copy of all rows.
  - `EngineState CabSoundEngine.State { get; }`
  - `void CabSoundEngine.SaveUndoPoint()` — remembers all tables, global/night levels and calibration (not night mode). The window calls it before each user gesture (button click, slider drag start, single slider step).
  - `void CabSoundEngine.Undo(long nowMs)` — restores the undo point (one level; then `CanUndo` false); apply volume + include for the running table; `DataChanged`. No-op without an undo point.
  - `void VolumeBook.ReplaceAll(IEnumerable<TableLevel> tables)`.

- [ ] **Step 1: Write the failing tests**
  - `State_ShowsRunningTableAppliedLevelsAndHeadroom` (VP.A: Applied == (-21, -3, -4, …), HeadroomDb 13, Tables.Count 2, CanUndo false).
  - `Undo_RestoresLevelsBeforeTheGesture` (SaveUndoPoint; SetLevels front 1; SetLevels front 2; Undo → Current.FrontDb -1, State.CanUndo false, last volume 43).
  - `Undo_AfterTableChange_RestoresEditedTable` (SaveUndoPoint; SetLevels VP.A Volume 50; TableChanged("VP.B"); Undo → Snapshot VP.A Volume 43; last SetVolume is VP.B's (System 100 → 100), not 43).
  - `Undo_RestoresCalibrationAndGlobal` (SaveUndoPoint; SetCalibration(-5,…); SetGlobal(50); Undo → Snapshot calibration -10/10/10, GlobalVolume 100).
  - `Undo_WithoutUndoPoint_DoesNothing` (Calls == 0).
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement**. The engine's `data` record already holds calibration/global/night; the undo point is `(CabSoundData data, List<TableLevel> tables)`.
- [ ] **Step 4: Run tests** → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: engine state snapshot and one-step undo`.

### Task 4: Table search + table source

**Files:**
- Create: `src/CabSound.Core/TableSearch.cs`
- Test: `tests/CabSound.Core.Tests/TableSearchTests.cs`

**Interfaces:**
- Produces:
  - `static IReadOnlyList<TableLevel> TableSearch.Filter(IEnumerable<TableLevel> tables, string text)` — case-insensitive "contains" on the name without its `VP.`/`FP.` prefix; empty/whitespace text → all; result sorted by display name (ordinal-ignore-case).
  - `static string TableSearch.DisplayName(string key)` — `"VP.Monster Bash (Williams 1998) LW"` → `"Monster Bash (Williams 1998) LW"`; other keys unchanged.
  - `static string TableSearch.Source(string key)` — `VP.` → "VPX", `FP.` → "Future Pinball", `"PinUP Popper"` → "Popper", else "System".

- [ ] **Step 1: Write the failing tests**: `Filter_MatchesAnywhereIgnoringCaseAndPrefix` ("bash" finds VP.Monster Bash; "vp." finds nothing among VP. tables), `Filter_EmptyText_ReturnsAllSorted`, `DisplayName_StripsPrefix`, `Source_ByKey` (4 cases incl. "Visual Pinball" → "System").
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement.** **Step 4: Run** → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: table search and source`.

### Task 5: Window plumbing (Workers.Run, StateChanged, tray entry, MainWindow shell)

**Files:**
- Modify: `src/CabSound.App/Workers.cs`, `src/CabSound.App/CabSoundApp.cs`
- Create: `src/CabSound.App/MainWindow.xaml`, `src/CabSound.App/MainWindow.xaml.cs`

**Interfaces:**
- Consumes: `CabSoundEngine.State` (Task 3).
- Produces:
  - `void Workers.Run(Action<CabSoundEngine> work)` — queues onto the engine thread (key presses use the same queue).
  - `event Action<EngineState>? Workers.StateChanged` — raised on the engine thread after every work item and table change (replace `UpdateStatus` with a method that sets `Status` and raises it).
  - `MainWindow(Workers workers)` with `void Show(EngineState state)` (called on the UI thread) and a `TabControl` with tabs "Now Playing", "Tables", "Calibration" (empty placeholders here).
- Tray: menu item "Open CabSound" at the top and `NotifyIcon.DoubleClick` → create once, `Show()` + `Activate()`; `Closing` → `e.Cancel = true; Hide()`. `StateChanged` → `Dispatcher.BeginInvoke(() => window.Show(state))` only while the window exists. On app Stop, close for real.
- Window: `WindowStartupLocation="CenterScreen"` (primary monitor), 900×600, `Title="CabSound"`, `ThemeMode="Dark"`. Must NOT use the pop-up's no-activate styles.

- [ ] **Step 1: Build** `dotnet build src\CabSound.App` → succeeds with the shell.
- [ ] **Step 2:** `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`. (Don't run a Debug copy beside the cabinet copy: the single-instance mutex blocks it. Window checks happen in Task 9.)
- [ ] **Step 3: Commit** `feat: CabSound window shell and engine state plumbing`.

### Task 6: Now Playing tab

**Files:**
- Create: `src/CabSound.App/NowPlayingView.xaml`, `.xaml.cs` (UserControl), `src/CabSound.App/LevelSlider.xaml`, `.xaml.cs` (UserControl: label, Slider, value text, written-level text, orange at limit, "beyond limit" badge)
- Modify: `src/CabSound.App/MainWindow.xaml(.cs)`

**Interfaces:**
- Consumes: `Workers.Run`, `EngineState`, `SetLevels`, `Reset`, `SaveUndoPoint`, `Undo`, `SetGlobal`, `SetNight`, `SetNightMode`, `TableSearch.DisplayName/Source`.
- `LevelSlider`: `void Show(int value, int min, int max, string written)`; `event Action<int>? Changed`; `event Action? GestureStarted` (Thumb.DragStarted, or a click/keyboard step that is not part of a drag).
- Rules:
  - While `Show` updates sliders, a `_showing` flag suppresses `Changed` (Review Focus 1). A slider showing a value beyond its range displays the clamped position plus the badge "beyond limit (+6)".
  - `GestureStarted` → `Run(e => e.SaveUndoPoint())`; `Changed` → `Run(e => e.SetLevels(current with {X = v}, now))` built from the latest `EngineState.Levels`.
  - Rows: Table volume (0..100, written = Windows volume = round(table × active level)), Backbox / Front exciters / Rear exciters (cut..boost, written = `Applied` dB), Night mode toggle, Global volume, Night volume. Header: display name (large) + source. Buttons: "Reset this table", "Undo" (enabled = `CanUndo`).

- [ ] **Step 1: Build** → succeeds. **Step 2:** `dotnet test` → `Failed: 0`.
- [ ] **Step 3: Commit** `feat: Now Playing tab`.

### Task 7: Tables tab

**Files:**
- Create: `src/CabSound.App/TablesView.xaml`, `.xaml.cs`
- Modify: `src/CabSound.App/MainWindow.xaml(.cs)`

**Interfaces:**
- Consumes: `EngineState.Tables`, `TableSearch.Filter/DisplayName`, `SetLevels`, `Reset`, `CopyLevels`, `SaveUndoPoint`, `LevelSlider`.
- Layout: search box + "N tables" count; `ListView` (multi-select) with columns Name (display), Volume, Backbox, Front, Rear (non-zero values bold/accent); right side: the four `LevelSlider`s for the single selected table.
- Buttons: "Copy levels to…" (enabled with exactly one selected: then pick targets by multi-selecting in a small dialog list with search, confirm "Copy <name>'s levels to N tables?") and "Reset selected" (confirm "Reset N tables to System volume and 0 dB?"). Both call `SaveUndoPoint` first.
- Refresh from state must keep the selection and scroll position (match by table name).

- [ ] **Step 1: Build** → succeeds. **Step 2:** `dotnet test` → `Failed: 0`.
- [ ] **Step 3: Commit** `feat: Tables tab with search, copy and reset`.

### Task 8: Calibration tab

**Files:**
- Create: `src/CabSound.App/CalibrationView.xaml`, `.xaml.cs`
- Modify: `src/CabSound.App/MainWindow.xaml(.cs)`

**Interfaces:**
- Consumes: `EngineState.Calibration/HeadroomDb/Applied`, `SetCalibration`, `SaveUndoPoint`, `LevelSlider` (range -30..+10).
- Shows three sliders (Backbox, Front exciters, Rear exciters), "Headroom: N dB", the running table's written levels, and the help text from the spec verbatim: "Balance the cabinet on the amp knobs first; use this for the rest. The loudest group sets the headroom for all."

- [ ] **Step 1: Build** → succeeds. **Step 2:** `dotnet test` → `Failed: 0`.
- [ ] **Step 3: Commit** `feat: Calibration tab`.

### Task 9: Publish + cabinet check + docs

**Files:**
- Modify: `HANDOFF.md`, `PLAN.md` (step E done/notes), `CLAUDE.md` (test count)

- [ ] **Step 1:** Stop the running CabSound (tray Exit), `publish-app.bat` → "Done", start `C:\vPinball\CabSound\App\CabSound.exe`.
- [ ] **Step 2: Owner check** (spec "Done when"): tray Open/double-click; close keeps running; table change shows within 2 s; slider changes sound + saved; cabinet key moves the slider; night switch follows magna+Launch; search; copy; reset (with confirm); calibration changes sound; System front +6 shows "beyond limit" and is not rewritten by just opening the window.
- [ ] **Step 3:** Update docs, `dotnet test` → `Failed: 0`, commit `docs: step E done`.
