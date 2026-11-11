# CabSound Owns Its Equalizer APO Files — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** CabSound writes one Equalizer APO file (`CabSound.txt`: filters → levels → jack swap), `config.txt` holds one Include line, and each table can have its own low cut.

**Architecture:** Pure text builders and readers in `CabSound.Core` (TDD). The engine gains low-cut and sound-setting changes that go through the existing `WriteScheduler`. The App adds a take-over preview, a Sound tab, low-cut pickers and two menu rows. "Back to PinVol" is removed.

**Tech Stack:** .NET 10, xUnit, WPF (built-in Fluent theme), System.Text.Json.

**Spec:** `docs/superpowers/specs/2026-11-11-own-eqapo-files-design.md`

## Global Constraints
- TDD: test first, see it fail, then implement. Run `dotnet test tests\CabSound.Core.Tests`; expect `Failed: 0`.
- Never write the owner's live `C:\Program Files\EqualizerAPO\config\*` from tests or while developing. Tests use temp folders.
- Engine is touched only on the engine thread (`Workers.Run`). Pop-up/menu windows never take focus.
- All Equalizer APO text uses `\r\n`. Files are written with `SafeFileWriter.Write`.
- Managed `config.txt` is exactly: `# Managed by CabSound -- do not edit (change sound settings in CabSound)\r\nInclude: CabSound.txt\r\n`
- Low-cut choices, in this order: Cabinet default (`null`), Off (`0`), `40`, `60`, `90`, `120` Hz.
- Original = backbox 90 Hz ×2, exciters 90 Hz ×2. Gentle = backbox 40 Hz ×1, exciters 60 Hz ×1.
- 250 Hz dip line: `Filter: ON PK Fc 250 Hz Gain -2 dB Q 1.0`. Jack swap line: `Copy: SL=RL SR=RR RL=SL RR=SR`.
- Match existing style: records, static classes, XML summaries in plain words, primary constructors.
- Commit after each task; end messages with `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`.

## Review Focus
1. Old `CabSound.json` (no `Sound`, no low-cut fields) must load with defaults and keep all 171 tables → Task 1 test.
2. `config.txt` with only `\n` line ends, lower-case commands or extra spaces must read the same → Task 3 test.
3. A found `config.txt` with no low cuts at all: preview must say Original will add 90 Hz cuts (not silently) → Task 3 test (`Notes`).
4. Take-over interrupted between the two writes must never leave an Include pointing at a missing file → Task 4 test (file order).
5. Low-cut change on a table that is not running must be saved but must not rewrite `CabSound.txt` → Task 5 test.

## File Structure
- Create `src/CabSound.Core/SoundSettings.cs` — `LowCutMode`, `SoundSettings`, `LowCutGroup`, `LowCutChoices`.
- Create `src/CabSound.Core/EqApoFile.cs` — builds `CabSound.txt`; takes over `AppliedLevels`/`Headroom`.
- Create `src/CabSound.Core/ConfigReader.cs` — reads a found `config.txt`. `ManagedConfig` lives here too.
- Modify `TableLevel.cs`, `CabSoundDataFile.cs`, `SwitchOver.cs`, `CabSoundEngine.cs`, `EngineState.cs`, `OverlayMenu.cs`.
- Delete `CabSoundIncludeFile.cs`, `EqApoConfigSwitcher.cs` and their test files.
- App: create `TakeOverDialog.cs`, `SoundView.cs`, `LowCutPicker.cs`; modify `Paths.cs`, `EngineOutput.cs`, `StartupFlow.cs`, `CabSoundApp.cs`, `MainWindow.cs`, `NowPlayingView.cs`, `TablesView.cs`, `MenuWindow.cs`.
- Test data: `TestData/config-20261110-2035.txt` (copy of the live config.txt), `TestData/config-pinvol-original.txt` (copy of `App\backups\config.txt.20261110-072121.bak`).

---

### Task 1: Data model

**Files:** Create `src/CabSound.Core/SoundSettings.cs`; modify `TableLevel.cs`, `CabSoundDataFile.cs`; tests `SoundSettingsTests.cs`, `CabSoundDataFileTests.cs`.

**Interfaces — Produces:**
```csharp
public enum LowCutMode { Original, Gentle }
public enum LowCutGroup { Backbox, Exciters }
public sealed record SoundSettings(LowCutMode LowCut = LowCutMode.Original, bool Dip250 = true,
    bool JacksSwapped = false, bool RattleWarned = false);
public static class LowCutChoices
{
    public static readonly IReadOnlyList<int?> All;            // null, 0, 40, 60, 90, 120
    public static int? Step(int? current, int direction);      // next/previous in All, stops at the ends
    public static string Label(int? value);                    // "Cabinet default", "Off", "40 Hz", ...
    public static bool IsRisky(LowCutGroup group, int? value); // exciters only: 0 or below 60
}
// TableLevel gains (after SubDb): int? BackboxLowCut = null, int? ExciterLowCut = null
// CabSoundData gains: SoundSettings? Sound = null;  [JsonIgnore] SoundSettings SoundOrDefault => Sound ?? new();
```

- [ ] **Step 1: Failing tests**
```csharp
[Fact] public void Step_WalksTheListAndStopsAtTheEnds()
{
    Assert.Equal(0, LowCutChoices.Step(null, +1));
    Assert.Equal(40, LowCutChoices.Step(0, +1));
    Assert.Equal(120, LowCutChoices.Step(120, +1));
    Assert.Null(LowCutChoices.Step(0, -1));
    Assert.Null(LowCutChoices.Step(null, -1));
    Assert.Equal(60, LowCutChoices.Step(55, +1)); // a value not in the list moves to the nearest one in that direction
}
[Theory]
[InlineData(null, "Cabinet default")] [InlineData(0, "Off")] [InlineData(90, "90 Hz")]
public void Label_IsPlainWords(int? value, string expected) => Assert.Equal(expected, LowCutChoices.Label(value));
[Fact] public void IsRisky_OnlyExcitersOffOrUnder60()
{
    Assert.True(LowCutChoices.IsRisky(LowCutGroup.Exciters, 0));
    Assert.True(LowCutChoices.IsRisky(LowCutGroup.Exciters, 40));
    Assert.False(LowCutChoices.IsRisky(LowCutGroup.Exciters, 60));
    Assert.False(LowCutChoices.IsRisky(LowCutGroup.Exciters, null));
    Assert.False(LowCutChoices.IsRisky(LowCutGroup.Backbox, 0));
}
// CabSoundDataFileTests
[Fact] public void Load_OldFileWithoutSoundOrLowCuts_UsesDefaults()
{
    File.WriteAllText(path, """{"Calibration":{"Backglass":-10,"Rear":10,"Front":10,"Sub":0},"SubConnected":false,"SsfLimitDb":10,"Tables":[{"Name":"VP.X","Volume":50,"Volume2":66,"BackglassDb":1,"RearDb":2,"FrontDb":3,"SubDb":0}]}""");
    var data = CabSoundDataFile.Load(path);
    Assert.Null(data.Sound);
    Assert.Equal(new SoundSettings(), data.SoundOrDefault);
    Assert.Null(data.Tables[0].BackboxLowCut);
    Assert.Null(data.Tables[0].ExciterLowCut);
}
[Fact] public void SaveLoad_KeepsSoundAndLowCuts() // round-trip Sound(Gentle,false,true,true) and a table with (0, 120)
```
- [ ] **Step 2:** Run tests → the new ones fail to compile.
- [ ] **Step 3:** Implement the types above.
- [ ] **Step 4:** Run all tests → pass (existing 326 still pass).
- [ ] **Step 5:** Commit `feat: sound settings and per-table low cut in the data model`.

---

### Task 2: `EqApoFile` (builds CabSound.txt)

**Files:** Create `src/CabSound.Core/EqApoFile.cs`, `tests/.../EqApoFileTests.cs`; delete `CabSoundIncludeFile.cs`; rename `CabSoundIncludeFileTests.cs` → merge its `AppliedLevels`/`Headroom` tests into `EqApoFileTests.cs` unchanged (class name only); update `CabSoundEngine.cs`, `Paths.cs`, `EqApoConfigSwitcher.cs` references so everything compiles (`EqApoConfigSwitcher` keeps a private `"CabSoundSSF.txt"` constant until Task 4 deletes it).

**Interfaces — Consumes:** Task 1 types. **Produces:**
```csharp
public static class EqApoFile
{
    public const string FileName = "CabSound.txt";
    public static GroupLevels AppliedLevels(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb); // moved as is
    public static int Headroom(TableLevel t, GroupLevels calibration, bool subConnected, int boostLimitDb);              // moved as is
    public static string Build(TableLevel t, GroupLevels calibration, SoundSettings sound, bool subConnected, int boostLimitDb);
}
```
Layout rule for `Build`: header line `# Updated by CabSound Automatically -- do not edit`, `Stage: post-mix`, then for each group in the order `L R` (backbox), `SL SR` (front), `RL RR` (rear): `Channel:` line, low-cut lines, dip line if `Dip250`, `Preamp: {n} dB`. Then `Channel: SUB` + `Preamp:` only when `subConnected`. Then, only when `JacksSwapped`: `Channel: all` and the swap line. Every line ends `\r\n`.
Low-cut lines for a group: table value `null` → mode's lines (Original: two `Filter: ON HP Fc 90 Hz`; Gentle: one at 40 for backbox / 60 for exciters); `0` → none; else one `Filter: ON HP Fc {n} Hz`. Front and rear both use `ExciterLowCut`.

- [ ] **Step 1: Failing tests**
```csharp
private static readonly TableLevel T = new("VP.X", 100, 66, 0, 0, 0);
private static readonly GroupLevels Cal = new(-10, 10, 10, 0); // boost limit 0 → applied -20 / 0 / 0

[Fact] public void Build_Original_SwapOn_IsExactlyTheSpecExample()
{
    var hp = "Filter: ON HP Fc 90 Hz\r\nFilter: ON HP Fc 90 Hz\r\nFilter: ON PK Fc 250 Hz Gain -2 dB Q 1.0\r\n";
    Assert.Equal(
        "# Updated by CabSound Automatically -- do not edit\r\nStage: post-mix\r\n" +
        "Channel: L R\r\n" + hp + "Preamp: -20 dB\r\n" +
        "Channel: SL SR\r\n" + hp + "Preamp: 0 dB\r\n" +
        "Channel: RL RR\r\n" + hp + "Preamp: 0 dB\r\n" +
        "Channel: all\r\nCopy: SL=RL SR=RR RL=SL RR=SR\r\n",
        EqApoFile.Build(T, Cal, new SoundSettings(JacksSwapped: true), false, 0));
}
[Fact] public void Build_Gentle_OneCutPerGroup_40Backbox_60Exciters()   // count HP lines: exactly 3; "Fc 40 Hz" once after "Channel: L R", "Fc 60 Hz" twice
[Fact] public void Build_TableLowCut_OverridesTheCabinetSetting()       // T with (BackboxLowCut: 120, ExciterLowCut: 0): one "Fc 120 Hz", no HP under SL SR / RL RR
[Fact] public void Build_DipOff_NoPkLines()
[Fact] public void Build_SwapOff_NoCopyLine_AndNoTrailingChannelAll()
[Fact] public void Build_Sub_OnlyWhenConnected_AfterRear_BeforeSwap()
[Fact] public void Build_Order_FiltersThenPreampInEveryGroup_SwapLast() // index checks on the lines
[Fact] public void Build_FrontLevelIsOnSlSr_RearOnRlRr()                // T with FrontDb -5, RearDb -4 → "Channel: SL SR…Preamp: -5 dB", "Channel: RL RR…Preamp: -4 dB"
```
- [ ] **Step 2:** Run → fail (type missing).
- [ ] **Step 3:** Implement; move `AppliedLevels`/`Headroom` bodies unchanged; engine's `Include()` calls `EqApoFile.Build(..., data.SoundOrDefault, ...)`; `Paths.Include` uses `EqApoFile.FileName`.
- [ ] **Step 4:** Run all tests → pass. `dotnet build src\CabSound.App` → 0 errors.
- [ ] **Step 5:** Commit `feat: EqApoFile builds CabSound.txt (filters, levels, jack swap)`.

---

### Task 3: `ConfigReader` and `ManagedConfig`

**Files:** Create `src/CabSound.Core/ConfigReader.cs`, `tests/.../ConfigReaderTests.cs`, the two TestData files (copy the live `config.txt` and the 07:21 backup; read-only copies).

**Interfaces — Produces:**
```csharp
public static class ManagedConfig
{
    public const string Text = "# Managed by CabSound -- do not edit (change sound settings in CabSound)\r\nInclude: CabSound.txt\r\n";
    public static bool IsOurs(string config); // equal to Text, ignoring \r and trailing blank lines
}
/// Carried = plain-word list of what CabSound takes over; Dropped / NotUnderstood = original lines; Notes = things the owner must know.
public sealed record FoundConfig(SoundSettings Sound, IReadOnlyList<string> Carried, IReadOnlyList<string> Dropped,
    IReadOnlyList<string> NotUnderstood, IReadOnlyList<string> Notes);
public static class ConfigReader { public static FoundConfig Read(string config); }
```
Reading rules (commands and channel names case-insensitive, any whitespace, `\n` or `\r\n`; comments and blank lines ignored):
- Track the current `Channel:`. Backbox = selection is exactly `L R`; exciters = selection holds SL, SR, RL and RR.
- `Filter: ON HP Fc N Hz` on backbox/exciters → collected. Backbox `[90,90]` + exciters `[90,90]` → Original. Backbox `[40]` + exciters `[60]` → Gentle. Anything else, including none: mode Original, the HP lines go to `NotUnderstood`, and `Notes` gets `"Low cuts found don't match Original or Gentle; CabSound starts on Original (two 90 Hz cuts on backbox and exciters)."`
- The dip line on both groups → `Dip250 = true`; on neither → false; other `PK`/`LP`/filters on backbox or exciters → `NotUnderstood`.
- `Copy:` matching `\bS[LR]\s*=\s*R[LR]\b` → `JacksSwapped = true`; any other `Copy:` → `NotUnderstood`.
- Dropped (expected, listed): every line under `Channel: SUB`, `Preamp:` under `Channel: all`, `Include: PinVolSSF.txt`, `Include: CabSoundSSF.txt`, `Device: all`, `Channel:` lines themselves.
- Everything else (other Includes, `Device:` not `all`, `Delay:`, `VSTPlugin:` …) → `NotUnderstood`.

- [ ] **Step 1: Failing tests**
```csharp
[Fact] public void Read_LiveConfigOf20261110_Original_Dip_Swapped_NothingNotUnderstood()
{
    var f = ConfigReader.Read(File.ReadAllText(Path.Combine("TestData", "config-20261110-2035.txt")));
    Assert.Equal(new SoundSettings(LowCutMode.Original, Dip250: true, JacksSwapped: true), f.Sound);
    Assert.Empty(f.NotUnderstood);
    Assert.Contains(f.Dropped, l => l.Contains("Preamp: -2 dB"));
    Assert.Contains(f.Dropped, l => l.Contains("Include: PinVolSSF.txt"));
    Assert.Contains(f.Dropped, l => l.Contains("LP Fc 120 Hz")); // dead SUB block
}
[Fact] public void Read_OriginalPinVolConfig_Original_Dip_NotSwapped()          // config-pinvol-original.txt; NotUnderstood empty
[Fact] public void Read_GentleCuts_IsGentle()                                   // "Channel: L R\nFilter: ON HP Fc 40 Hz\nChannel: SL SR RL RR\nFilter: ON HP Fc 60 Hz"
[Fact] public void Read_OddLowCuts_StartsOnOriginal_ListsThem_AndSaysSo()       // HP 70 on exciters → mode Original, NotUnderstood has the line, Notes not empty
[Fact] public void Read_NoLowCutsAtAll_SaysOriginalWillAddThem()                // "Include: PinVolSSF.txt" only → Notes not empty, Dip250 false
[Fact] public void Read_LfOnly_LowerCase_ExtraSpaces_ReadsTheSame()             // "channel:  l r\nfilter: on hp fc 90 hz\n..." equals the CRLF result
[Fact] public void Read_UnknownLines_AreNotUnderstood()                         // "Include: ThumpSSF.txt", "Delay: 5 ms", "Copy: SUB=0.5*L+0.5*R"
[Fact] public void IsOurs_OnlyForTheManagedText()                               // Text → true; Text with \n only → true; Text + "Preamp: 1 dB" → false; live config → false
```
- [ ] **Step 2:** Run → fail. **Step 3:** Implement. **Step 4:** Run all → pass.
- [ ] **Step 5:** Commit `feat: read a found config.txt for take-over`.

---

### Task 4: Take-over; remove rollback and the switcher

**Files:** Modify `src/CabSound.Core/SwitchOver.cs`, `tests/.../SwitchOverTests.cs`; delete `EqApoConfigSwitcher.cs`, `EqApoConfigSwitcherTests.cs`; App: remove `BackToPinVol` and its tray item in `CabSoundApp.cs` (the take-over call in `StartupFlow` is rewired in Task 6; until then make it compile with `SwitchOver.NeedsTakeOver`/`TakeOver` and no dialog).

**Interfaces — Consumes:** Tasks 1–3. **Produces:**
```csharp
public static class SwitchOver
{
    /// True when config.txt exists and isn't the managed text.
    public static bool NeedsTakeOver(string configPath);
    /// Backs up config.txt, writes CabSound.txt (built from `found.Sound` for the "System" table), then the managed config.txt.
    /// Returns data with Sound = found.Sound (RattleWarned kept from data) and SwitchOverBackup = the backup path.
    public static CabSoundData TakeOver(string configPath, string backupDir, DateTime now, CabSoundData data, FoundConfig found);
}
```
`CabSound.txt` goes next to `config.txt` (`Path.Combine(Path.GetDirectoryName(configPath)!, EqApoFile.FileName)`).

- [ ] **Step 1: Failing tests** (replace the old `SwitchOverTests` body; keep the temp-folder fixture)
```csharp
[Fact] public void NeedsTakeOver_TrueForPinVolConfig_FalseForManaged_FalseWhenMissing()
[Fact] public void TakeOver_BacksUp_WritesCabSoundTxt_ThenManagedConfig()
{
    var found = ConfigReader.Read(RealConfig);
    var data = SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults(), found);
    Assert.Equal(ManagedConfig.Text, File.ReadAllText(Config));
    Assert.Equal(RealConfig, File.ReadAllText(data.SwitchOverBackup!));
    Assert.StartsWith("# Updated by CabSound", File.ReadAllText(Path.Combine(_dir, "CabSound.txt")));
    Assert.Equal(found.Sound, data.Sound);
    Assert.False(SwitchOver.NeedsTakeOver(Config));
}
[Fact] public void TakeOver_KeepsRattleWarned()
[Fact] public void TakeOver_WhenCabSoundTxtCannotBeWritten_LeavesConfigUntouched()
{
    Directory.CreateDirectory(Path.Combine(_dir, "CabSound.txt")); // a folder with that name makes the write fail
    Assert.ThrowsAny<Exception>(() => SwitchOver.TakeOver(Config, Backups, Now, CabSoundData.Defaults(), ConfigReader.Read(RealConfig)));
    Assert.Equal(RealConfig, File.ReadAllText(Config));
}
```
- [ ] **Step 2:** Run → fail. **Step 3:** Implement; delete the switcher, its tests, `RollBack`, `BackToPinVol`. **Step 4:** Run all → pass; App builds.
- [ ] **Step 5:** Commit `feat: take-over writes managed config.txt; remove Back to PinVol`.

---

### Task 5: Engine and menu

**Files:** Modify `CabSoundEngine.cs`, `EngineState.cs`, `OverlayMenu.cs`; tests `CabSoundEngineWindowTests.cs`, `CabSoundEngineMenuTests.cs`, `OverlayMenuTests.cs`.

**Interfaces — Produces:**
```csharp
// CabSoundEngine
public void SetLowCut(string table, LowCutGroup group, int? value, long nowMs); // via Store(): saved; file rewritten only if table is running
public void SetSound(SoundSettings sound, long nowMs);                          // no-op when equal; else IncludeChanged + DataChanged
// EngineState gains a last member: SoundSettings Sound
// MenuRow gains BackboxLowCut, ExciterLowCut — placed right after RearExciters
// ApplyMenu: those rows call SetLowCut(CurrentTable, group, LowCutChoices.Step(current, e.Direction), nowMs)
```
`Reset` also sets both low cuts to `null`. `CopyLevels` copies both. Undo already restores whole rows; `SaveSettingsUndoPoint`/`Undo` also save and restore `Sound`.

- [ ] **Step 1: Failing tests**
```csharp
[Fact] public void SetLowCut_RunningTable_RewritesTheFileAndSaves()      // TableChanged("VP.X"); SetLowCut("VP.X", Exciters, 120, 0); Tick(300) → last include contains "Fc 120 Hz"; Tick(2000) → saved table has ExciterLowCut 120
[Fact] public void SetLowCut_OtherTable_SavesButDoesNotRewriteTheFile()  // include write count unchanged after Tick(300)
[Fact] public void SetLowCut_SameValue_DoesNothing()
[Fact] public void SetSound_Gentle_RewritesTheFile()                     // include contains "Fc 40 Hz" and "Fc 60 Hz"
[Fact] public void Reset_ClearsLowCuts()  [Fact] public void CopyLevels_CopiesLowCuts()  [Fact] public void Undo_RestoresLowCutAndSound()
[Fact] public void State_CarriesSound()
[Fact] public void ApplyMenu_ExciterLowCutRow_StepsThroughTheChoices()   // +1 from null → 0 ("Off"), +1 → 40; -1 at null stays null
[Fact] public void MainRows_HaveTheLowCutRowsAfterRearExciters()         // OverlayMenu.Rows(MenuPage.Main) order
```
Use the existing fake `IEngineOutput` in those test files.
- [ ] **Step 2:** Run → fail. **Step 3:** Implement. **Step 4:** Run all → pass.
- [ ] **Step 5:** Commit `feat: per-table low cut and sound settings in the engine and menu`.

---

### Task 6: App (no unit tests; build + manual check)

**Files:** Create `TakeOverDialog.cs`, `SoundView.cs`, `LowCutPicker.cs`; modify `StartupFlow.cs`, `EngineOutput.cs`, `MainWindow.cs`, `NowPlayingView.cs`, `TablesView.cs`, `MenuWindow.cs`.

**Interfaces — Consumes:** `SwitchOver.NeedsTakeOver/TakeOver`, `ConfigReader.Read`, `FoundConfig`, `engine.SetLowCut/SetSound`, `EngineState.Sound`, `LowCutChoices`.

- [ ] **Step 1: `TakeOverDialog`** — WPF window (code-only, like the other views). `static bool Confirm(string configText, FoundConfig found, string backupDir)`. Shows four read-only sections: "Found config.txt" (the text), "CabSound will carry over" (`Carried`), "Will be dropped" (`Dropped`), "Not understood — will be lost" (`NotUnderstood`, limit colour, hidden when empty), then `Notes`, and the line "A backup is saved in {backupDir}." Buttons **Take over** / **Cancel**.
- [ ] **Step 2: `StartupFlow` step 6** — replace the old take-over: if `apo != NotInstalled && SwitchOver.NeedsTakeOver(Paths.EqApoConfig)`: read, `TakeOverDialog.Confirm`; Cancel → log `"Take-over cancelled; exit"` and `return null`; OK → `TakeOver`, save data, log the backup path. If not needed: nothing.
- [ ] **Step 3: `EngineOutput.WriteInclude`** — message text `"Write CabSound.txt"`.
- [ ] **Step 4: `LowCutPicker`** — a labelled `ComboBox` over `LowCutChoices.All` showing `LowCutChoices.Label`; `Show(int? value)`, event `Changed(int?)`, no event while `Show` runs. Add two to `NowPlayingView` (running table) and `TablesView` (selected table), each calling `SaveUndoPoint([table])` then `SetLowCut`.
- [ ] **Step 5: Rattle warning (window)** — in the picker handler: if `LowCutChoices.IsRisky(group, value) && !state.Sound.RattleWarned`, show a message box "Low cuts under 60 Hz (or Off) send deep bass to the exciters. Listen for rattle and go back up if you hear it." and call `SetSound(state.Sound with { RattleWarned = true })`.
- [ ] **Step 6: `SoundView` + tab "Sound" in `MainWindow`** — radio buttons Original / Gentle with the Hz in the label, check boxes "250 Hz dip (−2 dB)" and "Side and Rear jacks swapped (Windows driver)". Each change: `SaveSettingsUndoPoint()` then `SetSound`. `ShowState` reflects `s.Sound`.
- [ ] **Step 7: `MenuWindow`** — labels "Backbox low cut" / "Exciter low cut"; value = `LowCutChoices.Label`, shown in the limit colour with " — listen for rattle" when `IsRisky`. (Simpler than the spec's "until the next press": the warning shows as long as the risky value is selected.)
- [ ] **Step 8:** `dotnet build src\CabSound.App -c Release` → 0 errors, 0 warnings. `dotnet test tests\CabSound.Core.Tests` → Failed: 0.
- [ ] **Step 9: Dry run without touching live files** — temporarily point `Paths.EqApoConfigDir` at a scratch folder holding a copy of the live `config.txt` (do not commit that change), run the app, check: preview content, Cancel leaves the folder untouched, Take over writes `CabSound.txt` + managed `config.txt` + backup, pickers and Sound tab rewrite `CabSound.txt`. Revert the path.
- [ ] **Step 10:** Commit `feat: take-over preview, Sound tab and low-cut pickers`.

---

### Task 7: Docs and hand-over

- [ ] Update `PLAN.md` (status, Sound engine, build order), `HANDOFF.md` (where things stand + the spec's six cabinet checks), `CLAUDE.md` (layout line, test count, "Back to PinVol removed; backup in App\backups").
- [ ] Commit `docs: CabSound owns its Equalizer APO files`.
- [ ] Do **not** publish to `App\` or start CabSound on the cabinet: take-over rewrites the live `config.txt`, which needs the owner's OK at the cabinet.
