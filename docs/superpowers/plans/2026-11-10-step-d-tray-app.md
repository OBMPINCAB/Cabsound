# Step D — Minimal Tray App Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A tray app (`CabSound.App`) that does PinVol's day-to-day job on the cabinet so PinVol can be removed.

**Architecture:** All decisions live in `CabSound.Core` (TDD): `CabSoundEngine` takes table changes and button actions and drives an `IEngineOutput`; helpers handle repeat, write grouping, imports, switch-over and startup. `CabSound.Platform` adds Windows pieces (audio device by ID, Equalizer APO check, PinVol process, shortcuts). `CabSound.App` (WPF + WinForms `NotifyIcon`) only wires them together.

**Tech Stack:** .NET 10, WPF (built-in Fluent theme), WinForms `NotifyIcon`, NAudio.Wasapi (already referenced), xUnit.

**Spec:** `docs/superpowers/specs/2026-11-10-step-d-tray-app-design.md` (read it first), plus `PLAN.md`.

## Global Constraints
- No new NuGet packages beyond what Core/Platform already reference.
- Data next to the exe: `CabSound.json`, `CabSound.log`, `backups\`. Use `AppContext.BaseDirectory`.
- Never write config.txt without a backup; PinVol files are read-only.
- Hook/joystick thread only queues work; no file or UI work on it.
- Pop-up never takes focus: `WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW`, shown without activating.
- Layout 1 only, **press-only** (hold bindings removed): btn 20/21 table ±1, 19/16 backbox ±1 dB, 17/18 front ±1 dB.
- Repeat: first repeat after 400 ms, then every 100 ms. Include written 300 ms after last SSF change; data file 2 s after last change; table change writes include at once.
- Test command: `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`. Git: `"C:\Program Files\Git\cmd\git.exe"` if `git` isn't on PATH. Commit messages end with the Co-Authored-By line.

## Review Focus
1. CabSound restarted after a crash while config.txt already points at CabSound → must **not** take a new backup over the PinVol-era one; rollback must restore the original. (Task 5 test `TakeOver_WhenAlreadyCabSound_KeepsFirstBackup`.)
2. Corrupt `CabSound.json` → must not silently re-import from PinVol and lose edits; app shows an error and exits. (Task 1 test `Load_CorruptFile_Throws`.)
3. Exit (tray Exit or Back to PinVol) with writes still pending → last change must be saved. (Task 4 test `Flush_WritesPendingIncludeAndData`.)
4. A table never seen before → System volume + 0 offsets, and it is saved after its first change. (Task 4 test `NewTable_IsSavedAfterFirstChange`.)
5. USB card renamed/re-numbered (it already went "2-" → "3-") → found again by name, ID updated. (Task 6 `AudioDevice.Find` falls back to name; checked by Probe `device`.)

---

### Task 1: Data file additions (device, display, switch-over backup) + PinVol settings import

**Files:**
- Modify: `src/CabSound.Core/CabSoundDataFile.cs`
- Create: `src/CabSound.Core/PinVolSettingsImport.cs`
- Test: `tests/CabSound.Core.Tests/CabSoundDataFileTests.cs`, `tests/CabSound.Core.Tests/PinVolSettingsImportTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record DisplaySettings(int X, int Y, int Width, int Height, int Rotation)` with `static DisplaySettings Default => new(0, 0, 400, 120, 0)`.
  - `CabSoundData` gains `string? DeviceId = null, string DeviceName = "USB Sound Device", DisplaySettings? Display = null, string? SwitchOverBackup = null` (optional trailing params, so step C callers still compile). Add `DisplaySettings DisplayOrDefault => Display ?? DisplaySettings.Default`.
  - `CabSoundDataFile.Load` throws `InvalidDataException` (message names the file) when JSON is unreadable.
  - `PinVolSettingsImport.Display(string pinVolSettingsText) -> DisplaySettings?` — parses `OSDPos = x,y,w,h` and `OSDRotation = r` via `KeyValueIniFile`; null if `OSDPos` missing/malformed; rotation defaults 0.

- [ ] **Step 1: Write failing tests**
  - `SaveThenLoad_RoundTripsNewFields`: data with `DeviceId "{0.0.0.00000000}.{bb89ed76-...}"`, `Display new(3610, 50, 180, 2035, 90)`, `SwitchOverBackup @"C:\x\config.txt.20261110-060116.bak"` round-trips equal.
  - `Load_OldFileWithoutNewFields_UsesDefaults`: file containing only step C fields → `DeviceId == null`, `DisplayOrDefault == DisplaySettings.Default`.
  - `Load_CorruptFile_Throws`: file text `"{ not json"` → `Assert.Throws<InvalidDataException>`.
  - `Display_ReadsPinVolOsd`: real line set `"OSDPos = 3610,50,180,2035\r\nOSDRotation = 90\r\n"` → `new DisplaySettings(3610, 50, 180, 2035, 90)`.
  - `Display_MissingOrBadPos_IsNull`: `""` and `"OSDPos = 1,2\r\n"` → null.
- [ ] **Step 2:** Run tests → FAIL (compile errors).
- [ ] **Step 3:** Implement. Wrap `JsonSerializer.Deserialize` in `try/catch (JsonException)` → `InvalidDataException`.
- [ ] **Step 4:** Run tests → PASS, `Failed: 0`.
- [ ] **Step 5:** Commit `Step D: data file device/display/backup fields, PinVol OSD import`.

### Task 2: RepeatTimer + press-only layout

**Files:**
- Create: `src/CabSound.Core/RepeatTimer.cs`
- Modify: `src/CabSound.Core/ControlLayouts.cs`
- Test: `tests/CabSound.Core.Tests/RepeatTimerTests.cs`, `tests/CabSound.Core.Tests/ControlLayoutsTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class RepeatTimer(int firstDelayMs = 400, int intervalMs = 100)` with `void Start(CabAction action, long nowMs)`, `void Stop(CabAction action)`, `IReadOnlyList<CabAction> Tick(long nowMs)`.
  - `ControlLayouts.PinVolStylePressOnly() -> List<Binding>` = `PinVolStyle()` without `Hold` bindings.

- [ ] **Step 1: Write failing tests**
  - `Tick_BeforeFirstDelay_Nothing`: Start(TableUp, 0); Tick(399) empty.
  - `Tick_AfterFirstDelay_RepeatsEveryInterval`: Start at 0; Tick(400) → [TableUp]; Tick(450) → []; Tick(500) → [TableUp].
  - `Tick_LateTick_FiresOncePerTick`: Start at 0; Tick(1000) → exactly one TableUp (no burst).
  - `Stop_EndsRepeat`: Start, Stop, Tick(1000) empty.
  - `TwoActions_RepeatIndependently`: Start(TableUp,0), Start(FrontUp,200); Tick(400) → [TableUp]; Tick(600) → contains FrontUp.
  - `PressOnly_VolumeUpActsOnPress`: `new GestureDetector(ControlLayouts.PinVolStylePressOnly(), 2000).Down(InputId.Joy(20), 0)` → `[CabAction.TableUp]`; and the layout has no `Hold` bindings.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement. After a repeat fires, next due = now + interval (not catch-up).
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `Step D: RepeatTimer and press-only layout`.

### Task 3: WriteScheduler

**Files:**
- Create: `src/CabSound.Core/WriteScheduler.cs`
- Test: `tests/CabSound.Core.Tests/WriteSchedulerTests.cs`

**Interfaces:**
- Produces: `public sealed class WriteScheduler(int includeDelayMs = 300, int dataDelayMs = 2000)` with `void IncludeChanged(long nowMs)`, `void DataChanged(long nowMs)`, `(bool Include, bool Data) Due(long nowMs)` (returns true once per pending change, then clears it), `(bool Include, bool Data) TakeAll()` (everything pending, for flush).

- [ ] **Step 1: Write failing tests**
  - `Include_DueAfterDelayFromLastChange`: changes at 0 and 200 → Due(400).Include false, Due(500).Include true, Due(600).Include false.
  - `Data_DueAfterTwoSeconds`: DataChanged(0) → Due(1999).Data false, Due(2000).Data true.
  - `TakeAll_ReturnsPendingAndClears`: IncludeChanged(0), DataChanged(0) → TakeAll() == (true, true); then TakeAll() == (false, false).
  - `NothingChanged_NothingDue`: Due(10_000) == (false, false).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `Step D: WriteScheduler`.

### Task 4: CabSoundEngine

**Files:**
- Create: `src/CabSound.Core/CabSoundEngine.cs` (engine + `IEngineOutput` + `PopupInfo`)
- Test: `tests/CabSound.Core.Tests/CabSoundEngineTests.cs` (with a `FakeOutput` recording calls)

**Interfaces:**
- Consumes: `VolumeBook`, `CabSoundIncludeFile.Build(t, calibration, subConnected)`, `WriteScheduler` (Task 3), `CabSoundData` (Task 1).
- Produces:
  - `public interface IEngineOutput { void SetVolume(int percent); void WriteInclude(string text); void SaveData(CabSoundData data); void ShowPopup(PopupInfo info); }`
  - `public sealed record PopupInfo(string Table, string Group, string Value, bool AtLimit)` — Group is `"Table volume"`, `"Backbox"` or `"Front exciters"`; Value is `"43"` for volume, `"-3 dB"` for SSF (offset, signed, e.g. `"+2 dB"`).
  - `public sealed class CabSoundEngine(CabSoundData data, IEngineOutput output)` with `string CurrentTable`, `void TableChanged(string key, long nowMs)`, `void Handle(CabAction action, long nowMs)`, `void Tick(long nowMs)`, `void Flush()`, `CabSoundData Snapshot()` (data with current tables).
  - Ignores actions it doesn't handle (Mute, OpenMenu, NightMode, Adjust*, NextGroup) — no output.

- [ ] **Step 1: Write failing tests** (book: System 100/66 0/0/0, `VP.A` 43/66 2/0/-1; calibration (-10,10,10,0); subConnected false)
  - `TableChanged_SetsVolumeAndWritesIncludeAtOnce`: TableChanged("VP.A",0) → SetVolume(43); WriteInclude contains `"Channel: L R\r\nPreamp: -18 DB"` (totals backbox -8 / rear 10 / front 9 → headroom 10).
  - `TableUp_SetsVolumeAtOnce_AndShowsPopup`: Handle(TableUp) → SetVolume(44); popup `("VP.A","Table volume","44",false)`.
  - `BackglassUp_WritesIncludeOnlyAfterDelay`: Handle(BackglassUp, 0) → no WriteInclude at Tick(299); one at Tick(300); popup Value `"+3 dB"`.
  - `Changes_SaveDataAfterTwoSeconds`: Handle(FrontDown,0) → SaveData not at Tick(1999), once at Tick(2000), saved tables contain `VP.A` FrontDb -2.
  - `AtLimit_FlagsPopup`: table with BackglassDb 10 → Handle(BackglassUp) popup AtLimit true.
  - `NewTable_IsSavedAfterFirstChange`: TableChanged("VP.New") → SetVolume(100); Handle(TableDown); Flush → saved tables contain `VP.New` volume 99, offsets 0.
  - `Flush_WritesPendingIncludeAndData`: Handle(BackglassUp, 0); Flush() → one WriteInclude and one SaveData, nothing more on Tick(10_000).
  - `UnhandledActions_DoNothing`: Handle(OpenMenu) → no calls.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `Step D: CabSoundEngine`.

### Task 5: SwitchOver + StartupPlan

**Files:**
- Create: `src/CabSound.Core/SwitchOver.cs`, `src/CabSound.Core/StartupPlan.cs`
- Test: `tests/CabSound.Core.Tests/SwitchOverTests.cs`, `tests/CabSound.Core.Tests/StartupPlanTests.cs`

**Interfaces:**
- Consumes: `EqApoConfigSwitcher`, `SafeFileWriter.Write/Backup`, `CabSoundData.SwitchOverBackup`.
- Produces:
  - `SwitchOver.TakeOver(string configPath, string backupDir, DateTime now, CabSoundData data) -> CabSoundData` — if `ActiveOwner == "PinVol"`: backup, `UseCabSound`, write, return data with `SwitchOverBackup` = backup path. If already CabSound: rewrite with `UseCabSound` (idempotent) and keep `SwitchOverBackup`.
  - `SwitchOver.RollBack(string configPath, CabSoundData data) -> CabSoundData` — if backup file exists: copy it over config (via `SafeFileWriter.Write`), else write `UsePinVol(current)`. Returns data with `SwitchOverBackup = null`.
  - `public enum StartupStep { AddCabSound, RemoveCabSound, ParkPinVol, RestorePinVol }`; `StartupPlan.Enable(IEnumerable<string> startupFiles, IEnumerable<string> parkedFiles) -> List<StartupStep>` and `StartupPlan.Disable(...)` same params. Files are names like `"PinVol.exe - Shortcut.lnk"`, `"CabSound.lnk"`; PinVol shortcut = name contains `"PinVol"` (case-insensitive).

- [ ] **Step 1: Write failing tests** (temp dir, like `SafeFileWriterTests`)
  - `TakeOver_FromPinVol_BacksUpAndSwitches`: config = step C test `RealConfig` → file contains `Include: CabSoundSSF.txt` and `# Off while CabSound is active: Preamp: -5 dB`; returned `SwitchOverBackup` file equals original text.
  - `TakeOver_WhenAlreadyCabSound_KeepsFirstBackup`: TakeOver twice (second with returned data) → same `SwitchOverBackup`, only one `.bak` in backupDir.
  - `RollBack_RestoresOriginalExactly`: TakeOver then RollBack → config text == original; returned backup null.
  - `RollBack_WithoutBackup_UsesSwitcher`: config already CabSound, data backup null → file == `UsePinVol(text)`.
  - `Enable_ParksPinVolAndAddsCabSound`: startup `["PinVol.exe - Shortcut.lnk","PinUpMenu.exe - Shortcut.lnk"]` → `[ParkPinVol, AddCabSound]`.
  - `Enable_AlreadyDone_NoSteps`: startup `["CabSound.lnk"]`, parked `["PinVol.exe - Shortcut.lnk"]` → `[]`.
  - `Disable_RestoresPinVolAndRemovesCabSound`: startup `["CabSound.lnk"]`, parked `["PinVol.exe - Shortcut.lnk"]` → `[RemoveCabSound, RestorePinVol]`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS.
- [ ] **Step 5:** Commit `Step D: SwitchOver and StartupPlan`.

### Task 6: Platform — AudioDevice + EqApoCheck (+ Probe commands)

**Files:**
- Create: `src/CabSound.Platform/AudioDevice.cs`, `src/CabSound.Platform/EqApoCheck.cs`
- Modify: `tools/CabSound.Probe/Program.cs` (dispatch `device`, `eqapo` like `tone`)

**Interfaces:**
- Produces:
  - `AudioDevice.Find(string? id, string nameHint) -> MMDevice?` — active render device with that ID; else first active render device whose `DeviceFriendlyName` or `FriendlyName` contains `nameHint`; else null.
  - `AudioDevice.SetVolume(MMDevice d, int percent)` (clamp 0–100). `SystemVolume` stays for the Probe.
  - `EqApoCheck.Status(string deviceId) -> EqApoStatus` with `public enum EqApoStatus { NotInstalled, NotOnDevice, Active }`. Installed = `HKLM\SOFTWARE\EqualizerAPO` exists. Active = any value under `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{guid}\FxProperties` contains `{EC1CC9CE-FAED-4822-828A-82A81A6F018F}` (case-insensitive), where `{guid}` is the part of the endpoint ID after the last `.`.
  - `EqApoCheck.ConfiguratorPath = @"C:\Program Files\EqualizerAPO\Configurator.exe"`.

- [ ] **Step 1:** Implement both; add Probe `device` (prints found device name + ID via `Find(null, "USB Sound Device")`) and `eqapo` (prints `Status`).
- [ ] **Step 2:** Run `dotnet run --project tools\CabSound.Probe -c Release -- device` → expected: `Speakers (3- USB Sound Device)` with ID ending `{bb89ed76-…}`. Run `-- eqapo` → `Active`.
- [ ] **Step 3:** Commit `Step D: AudioDevice and EqApoCheck (Probe checked)`.

### Task 7: Platform — PinVolProcess + StartupFolder

**Files:**
- Create: `src/CabSound.Platform/PinVolProcess.cs`, `src/CabSound.Platform/StartupFolder.cs`

**Interfaces:**
- Produces:
  - `PinVolProcess.Running() -> Process?` (name `PinVol`); `PinVolProcess.Close(Process p)` — `CloseMainWindow`, wait 3 s, then `Kill`; `PinVolProcess.Start(string exePath)`; `PinVolProcess.ExePath(Process p) -> string?`.
  - `StartupFolder.Path` = `Environment.GetFolderPath(SpecialFolder.Startup)`; `StartupFolder.Apply(IEnumerable<StartupStep> steps, string parkDir, string cabSoundExe)` — AddCabSound creates `CabSound.lnk` (COM `WScript.Shell` via `Type.GetTypeFromProgID` + `dynamic`), RemoveCabSound deletes it, ParkPinVol/RestorePinVol move the PinVol `.lnk` between Startup and `parkDir` (`backups\startup`). `StartupFolder.Files(string dir) -> List<string>` (file names).
- [ ] **Step 1:** Implement. No automated test (Windows side effects); exercised in Task 9's cabinet check.
- [ ] **Step 2:** `dotnet build` the Probe → `Build succeeded`. Commit `Step D: PinVolProcess and StartupFolder`.

### Task 8: CabSound.App — tray, start-up flow, input + engine threads, pop-up

**Files:**
- Create: `src/CabSound.App/CabSound.App.csproj` (`net10.0-windows`, `UseWPF` + `UseWindowsForms`, `OutputType WinExe`, refs Platform), `App.xaml(.cs)` (Fluent theme via `ThemeMode="Dark"`), `TrayIcon.cs`, `Popup.xaml(.cs)`, `Startup.cs` (start-up flow), `Workers.cs` (input + engine threads), `EngineOutput.cs` (`IEngineOutput` impl), `Log.cs`.
- Modify: `run-tests.bat` unchanged; add `run-app.bat` (tests + build + run App).

**Interfaces:**
- Consumes: everything from Tasks 1–7.

Behaviour (from the spec, decisions in Global Constraints):
- **Start-up flow (`Startup.cs`):**
  1. Single instance (named mutex `CabSound.App`); second start → exit.
  2. `CabSoundDataFile.Load`; `InvalidDataException` → message box naming the file, exit (never re-import over it).
  3. File missing → import: PinVol folder default `C:\Users\PINBALL\Desktop\PinVol-20251008` (folder picker if missing) → `PinVolImport.FromPinVol(PinVolTablesFile.Parse(...))` + `PinVolSettingsImport.Display(...)`; save immediately.
  4. Device: `AudioDevice.Find(data.DeviceId, data.DeviceName)`; store found ID in data; none → tray warning.
  5. `PinVolProcess.Running()` → message box "PinVol is running. Close PinVol and let CabSound take over?" Yes → remember `ExePath`, Close; No → exit.
  6. `SwitchOver.TakeOver(config, backups, now, data)`; save data.
  7. `EqApoCheck.Status` not Active → tray balloon + "Fix Equalizer APO…" menu item (starts Configurator).
- **Workers.cs:** input thread polls `JoystickReader` every 20 ms → `GestureDetector(ControlLayouts.PinVolStylePressOnly(), 2000)` → enqueue actions; on Down `RepeatTimer.Start`, on Up `Stop`, `Tick` each poll → enqueue. Engine thread: `BlockingCollection<Action>` with 50 ms take timeout → `engine.Tick`; table poll every 2 s via `TableWatcher.CurrentKey()` on the engine thread → `TableChanged` when key differs. All engine calls on the engine thread only. Every loop body wrapped in try/catch → `Log`.
- **EngineOutput.cs:** `SetVolume` → `AudioDevice.SetVolume` (skip if no device); `WriteInclude` → `SafeFileWriter.Write(@"C:\Program Files\EqualizerAPO\config\CabSoundSSF.txt", text)`; `SaveData` → `CabSoundDataFile.Save(<exe dir>\CabSound.json, data)`; `ShowPopup` → `Dispatcher.BeginInvoke` to the pop-up. Failures → `Log` + tray warning.
- **Popup:** borderless, topmost, `ShowActivated=false`, extended styles from Global Constraints set in `SourceInitialized`; position/size from `DisplayOrDefault`, content rotated by `Rotation` (`LayoutTransform`); text = table, group, value; red value when `AtLimit`; hides 2 s after last show.
- **Tray menu:** status line (current table + volume/backbox/front) · Start with Windows (checked state from `StartupFolder.Files`; toggles via `StartupPlan.Enable/Disable` + `StartupFolder.Apply`) · Back to PinVol · Open data folder · Exit.
- **Exit:** stop workers, `engine.Flush()`, dispose tray.
- **Back to PinVol:** stop workers, Flush, `SwitchOver.RollBack`, save data, `StartupPlan.Disable` + Apply, start PinVol (remembered path, else `C:\Users\PINBALL\Desktop\PinVol-20251008\PinVol.exe`), exit.
- **Log.cs:** append timestamped lines to `CabSound.log`; also `AppDomain.UnhandledException` and `DispatcherUnhandledException`.

- [ ] **Step 1:** Create the project and files above; `dotnet build src\CabSound.App -c Release` → `Build succeeded`, 0 warnings from new code.
- [ ] **Step 2:** `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`.
- [ ] **Step 3:** Commit `Step D: CabSound.App tray app`.

### Task 9: Cabinet check + docs

**Files:**
- Modify: `PLAN.md` (step D status, "Confirmed on the cabinet"), `HANDOFF.md`, `CLAUDE.md` (layout + test count).

- [ ] **Step 1:** Publish/run from `C:\vPinball\CabSound` (data next to exe). Owner checks, one at a time, recording results:
  1. First run imports (tray status shows a known table's levels after launch).
  2. PinVol prompt → Yes → PinVol closes; config.txt now `Include: CabSoundSSF.txt`, `-5 dB` commented; backup in `backups\`.
  3. Launch a table from Popper → status shows it; volume matches its PinVol row.
  4. Buttons 20/21, 19/16, 17/18 mid-game: pop-up shows, levels change, repeat on hold, no flipper/magna/Start side effects, no lag.
  5. Turn amp up once (~5 dB) → loudness matches PinVol.
  6. Exit + restart → levels remembered.
  7. Back to PinVol → config.txt hash equals the backup; PinVol running; Startup shortcut back.
  8. Take over again; Start with Windows on → reboot → CabSound runs, PinVol doesn't.
- [ ] **Step 2:** Update docs with results; commit `Step D: cabinet check results`.
