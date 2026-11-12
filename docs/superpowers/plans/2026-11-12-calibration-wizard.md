# Calibration Wizard + Exciter Limit Check Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A wizard on the Calibration tab that sets the three calibration numbers to equal loudness with a phone
meter (amp knobs first, typed fine trim, verify, left/right check), plus a by-ear check that finds the lowest
clean exciter low cut.

**Architecture:** All decisions live in Core as pure, unit-tested classes: the noise generator, the arithmetic,
and one state machine per window. The engine gets a "calibration mode" that writes a trial `CabSound.txt` and
ignores level keys. Platform gets one player for a sample source; the two WPF windows are thin shells over the
state machines.

**Tech Stack:** .NET 10, C#, xUnit (`tests\CabSound.Core.Tests`), NAudio (WASAPI shared), WPF (built-in Fluent theme).

**Spec:** `docs/superpowers/specs/2026-11-12-calibration-wizard-design.md` (read it with this plan; all owner-facing
texts and numbers come from it).

## Global Constraints

- TDD: every Core change starts with a failing test. Run `dotnet test tests\CabSound.Core.Tests` after each task;
  it must end with `Failed: 0` (473 passed before this plan).
- Match the existing style: file-scoped namespaces, primary constructors, `///` summaries in plain words, small files.
- The engine thread is the only writer of `CabSound.txt` and `CabSound.json`; windows reach the engine only through
  `Workers.Run((engine, nowMs) => ...)`. No file or audio work on the keyboard-hook thread.
- Channels (7.1 order FL FR FC LFE BL BR SL SR): backbox = 0 1, front exciters = 4 5 (RL RR), rear exciters = 6 7 (SL SR).
- Noise: −20 dBFS RMS, fade-in 0.5 s; level noise 500–2000 Hz; low noise 30–200 Hz.
- Calibration values are whole dB, never below −30. Boost limit comes from `data.SsfBoostLimitDb` (6 on the cabinet).
- A reading is 30–110 dB, one decimal, comma or point. Spread, check and left/right limits are all 2 dB.
- Never touch the owner's live files from tests or tools: no test writes outside its temp folder; nothing in this
  plan edits `config.txt`, `VPinballX.ini` or Popper files. Publishing to `App` is the owner's call (last task).
- Commit after every task on branch `step-f/menu`; end commit messages with
  `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`.

## Review Focus

1. A typed reading that is not a clean number (`" 74,5 "`, `"75 dB"`, empty, `"-"`): accepted when it is a number
   with spaces around it, otherwise refused with a hint; never an exception. → Task 2.
2. CabSound exits (or `Flush` runs) while a calibration window is open: the normal `CabSound.txt` and the table's
   volume must be written, not the trial state. → Task 4.
3. Calibration set by hand above 0 (up to +10) before the limit check: no group may be written above 0 dB. → Task 4.
4. Back from a later wizard step and forward again: the old readings of the steps passed again are gone, not mixed
   with new ones. → Task 5.
5. `CabSound.json` from before this plan (no `CalibratedOn`, `CalibratedValues`, `ExciterLimit`): loads, shows
   "not calibrated" / "not measured", and the rattle warning behaves as today. → Task 3.

---

### Task 1: BandNoise (the noise generator)

**Files:**
- Create: `src/CabSound.Core/BandNoise.cs`
- Test: `tests/CabSound.Core.Tests/BandNoiseTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public sealed class BandNoise
  {
      public const double LevelDb = -20, FadeSeconds = 0.5;
      public BandNoise(int sampleRate, int channels, int[] activeChannels, double lowHz, double highHz, int seed = 1);
      public static BandNoise Level(int sampleRate, int channels, int[] activeChannels, int seed = 1); // 500–2000 Hz
      public static BandNoise Low(int sampleRate, int channels, int[] activeChannels, int seed = 1);   // 30–200 Hz
      public int Read(float[] buffer, int offset, int count); // interleaved, same shape as TestTone.Read
  }
  ```

- [ ] **Step 1: Write the failing tests** (rate 48000, 8 channels; helper `Read(noise, frames)` as in `TestToneTests`;
  helper `Rms(buffer, channel, fromFrame)`; helper `BandShare(buffer, channel, loHz, hiHz)` = share of the energy
  inside the band, from a plain DFT over 8192 frames taken after the fade):
  - `OnlyActiveChannelsPlay`: `Level(.., [4, 5])`, 1 s → every sample of channels 0–3, 6, 7 is exactly 0; channels 4 and 5 are not all 0.
  - `LevelIsMinus20DbfsAfterTheFade`: RMS of 2 s after the first 0.5 s, per active channel, within ±1 dB of −20 dBFS; for `Level` and for `Low`.
  - `NeverClips`: 5 s, every `|sample| < 1`.
  - `TwoChannelsOfAPairDiffer`: correlation of channels 4 and 5 over 2 s is between −0.2 and 0.2.
  - `FadesIn`: RMS of the first 50 ms is under a quarter of the RMS after 0.5 s.
  - `LevelNoiseStaysInItsBand`: `BandShare(.., 250, 4000) > 0.95`. `LowNoiseStaysInItsBand`: `BandShare(.., 15, 400) > 0.95`.
  - `SameSeedSameSamples` and `DifferentSeedDifferentSamples`.
  - `SingleChannelWorks`: `Level(.., [6])` plays on channel 6 only.
  - `TooFewChannels_Throws`: 2-channel device with channel 4 → `ArgumentException` (same message style as `TestTone`).

- [ ] **Step 2: Run** `dotnet test tests\CabSound.Core.Tests --filter BandNoiseTests` → fails to compile (`BandNoise` missing).

- [ ] **Step 3: Implement `BandNoise`.** Approach (the tests leave it open):
  - One generator per active channel, each with its own `Random(seed + channelIndex)`.
  - White noise → pink with Paul Kellett's 3-pole "economy" filter → band-pass = two cascaded 2nd-order Butterworth
    high-passes at `lowHz` and two cascaded 2nd-order Butterworth low-passes at `highHz` (RBJ biquads, Q 0.7071).
  - Gain: in the constructor run a copy of the chain (same seed) for 2 s, measure its RMS, and set the gain so the
    RMS is `LevelDb`; then hard-limit each sample to ±0.99.
  - Fade: multiply by `min(1, frame / (FadeSeconds * sampleRate))`.

- [ ] **Step 4: Run** the filter again → all pass. Run the whole suite → `Failed: 0`.

- [ ] **Step 5: Commit** `feat: band-limited pink noise for calibration`.

---

### Task 2: CalibrationMath

**Files:**
- Create: `src/CabSound.Core/CalibrationMath.cs`
- Test: `tests/CabSound.Core.Tests/CalibrationMathTests.cs`

**Interfaces:**
- Consumes: `GroupLevels(int Backglass, int Rear, int Front, int Sub)` (note the order: Rear before Front).
- Produces:
  ```csharp
  public static class CalibrationMath
  {
      public const double MinReading = 30, MaxReading = 110, LimitDb = 2.0, FloorDb = -30;
      public static double? ParseReading(string? text);                     // null = not a valid reading
      public static double Median(IReadOnlyList<double> readings);          // 3 or 4 readings
      public static double Spread(IReadOnlyList<double> readings);          // 3 or 4 readings
      public static GroupLevels NewCalibration(double backbox, double front, double rear);   // Sub = 0
      public static bool CheckPasses(double backbox, double front, double rear);
      public static GroupLevels Correct(GroupLevels trial, double backbox, double front, double rear);
      public static double PairDifference(double left, double right);       // left − right, 1 decimal
      public static bool PairIsEven(double difference);
  }
  ```

- [ ] **Step 1: Write the failing tests:**
  - `ParseReading`: `"75"` → 75; `"74.5"` and `"74,5"` → 74.5; `" 74,5 "` → 74.5; `"74.56"` → 74.6 (rounded to one
    decimal); `"30"` → 30; `"110"` → 110; `"29.9"`, `"110.1"`, `"75 dB"`, `""`, `null`, `"-"`, `"1e2"`, `"7 5"` → null.
    Parsing must not depend on the PC's culture (test with `CultureInfo.CurrentCulture` set to `de-DE` and `en-US`).
  - `Median`: `[70, 72, 71]` → 71. Four readings `[70, 71, 72, 80]` → 71 (the one farthest from the middle of the two
    centre values is dropped, then the median of three); tie `[70, 71, 72, 73]` → drop the highest → 71.
  - `Spread`: `[70, 72, 71]` → 2.0; `[70, 71, 72, 80]` → 2.0 (same three as `Median`).
  - `NewCalibration(backbox: 78.4, front: 75.0, rear: 76.6)` → `new GroupLevels(Backglass: -3, Rear: -2, Front: 0, Sub: 0)`.
    All equal → 0 / 0 / 0. `x.5` rounds away from zero (`75.0` vs `77.5` → −3). `(110, 30, 30)` → Backglass −30 (floor).
  - `CheckPasses`: `(75, 77, 76)` → true (exactly 2.0); `(75, 77.1, 76)` → false.
  - `Correct(trial: (Backglass -3, Rear -2, Front 0, Sub 0), backbox: 77.2, front: 75.0, rear: 75.1)` →
    Backglass −5, Rear −2, Front 0. After the correction the highest of the three is shifted to 0:
    `Correct((0, 0, -4, 0), backbox: 76, front: 74, rear: 76)` → `(-2, -2, -4, 0)` then shift → `(0, 0, -2, 0)`.
    Floor −30 holds. `Sub` is passed through unchanged.
  - `PairDifference(76.26, 74.0)` → 2.3; `PairIsEven(1.9)` and `PairIsEven(-1.9)` → true; `PairIsEven(2.0)` and `(-2.0)` → false.

- [ ] **Step 2: Run** `--filter CalibrationMathTests` → fails to compile.

- [ ] **Step 3: Implement.** `ParseReading`: trim, replace `,` with `.`, accept only `^\d{1,3}(\.\d+)?$`, parse with
  `CultureInfo.InvariantCulture`, round to one decimal (away from zero), range check. `NewCalibration`: lowest median
  is the reference; each group = `round(lowest − own)`, clamped at `FloorDb`. `Correct`: per group
  `trial + round(lowest reading − own reading)`, then subtract the highest of the three results, then clamp.

- [ ] **Step 4: Run** → pass; whole suite `Failed: 0`.

- [ ] **Step 5: Commit** `feat: calibration arithmetic`.

---

### Task 3: Data fields and the measured rattle limit

**Files:**
- Modify: `src/CabSound.Core/CabSoundDataFile.cs` (record `CabSoundData`, its summary)
- Modify: `src/CabSound.Core/SoundSettings.cs` (`LowCutChoices`)
- Modify callers of `LowCutChoices.IsRisky`: `src/CabSound.App/LowCutPicker.cs:52`, `src/CabSound.App/MenuWindow.cs:119`,
  `src/CabSound.App/PresetsView.cs:126`
- Modify: `src/CabSound.Core/EngineState.cs`, `src/CabSound.Core/CabSoundEngine.cs` (`State` only)
- Test: `tests/CabSound.Core.Tests/LowCutChoicesTests.cs` (existing file if there is one for `LowCutChoices`, else create),
  `tests/CabSound.Core.Tests/CabSoundDataFileTests.cs` (existing)

**Interfaces:**
- Produces:
  ```csharp
  /// Cut as the cabinet low-cut choices: null = two 90 Hz cuts, 0 = off, else Hz. MeasuredOn = "yyyy-MM-dd".
  public sealed record ExciterLimit(int? Cut, string MeasuredOn);

  // CabSoundData: three new optional parameters at the end
  string? CalibratedOn = null, GroupLevels? CalibratedValues = null, ExciterLimit? ExciterLimit = null

  // LowCutChoices
  public static readonly IReadOnlyList<int?> ProtectiveOrder = [150, 120, null, 90, 60, 50, 40, 0]; // safest first
  public static bool IsRisky(LowCutGroup group, int? value, ExciterLimit? limit);
  public static bool IsRisky(Preset preset, LowCutGroup group, int? tableCut, ExciterLimit? limit);

  // EngineState: four new parameters at the end
  bool Calibrating, string? CalibratedOn, bool CalibrationChangedByHand, ExciterLimit? ExciterLimit
  ```
  The old two `IsRisky` overloads without `limit` are removed (all callers pass `state.ExciterLimit`).

- [ ] **Step 1: Write the failing tests:**
  - `IsRisky_NoLimit_IsTodaysRule`: exciters, limit null: `0`, `40`, `50` risky; `60`, `90`, `120`, `150`, `null` not. Backbox: never.
  - `IsRisky_WithLimit_MoreOpenThanTheLimitIsRisky`, as a theory over every entry of `ProtectiveOrder` for
    `limit.Cut = 90`: `150`, `120`, `null`, `90` → false; `60`, `50`, `40`, `0` → true. For `limit.Cut = 0`: nothing risky.
    For `limit.Cut = 150`: everything except `150` risky. For `limit.Cut = null` (two 90 Hz): `90` and below risky.
  - `IsRisky_PresetOverload_UsesTheTablesOwnCutElseThePresets` with a limit.
  - `OldFile_LoadsWithoutTheNewFields`: JSON text without the three fields → all three null.
  - `NewFields_RoundTrip`: save + load keeps `CalibratedOn "2026-11-12"`, `CalibratedValues`, `ExciterLimit(null, ...)`
    and `ExciterLimit(60, ...)` (a null `Cut` inside a present `ExciterLimit` must survive).
  - Engine: `State_ShowsCalibrationInfo`: data with `CalibratedOn` and `CalibratedValues == Calibration` →
    `CalibrationChangedByHand` false; after `SetCalibrationGroup(SsfGroup.Front, -1, 0)` → true. No `CalibratedOn` → false.
    (Put it in `tests/CabSound.Core.Tests/CabSoundEngineCalibrationTests.cs`, new; copy the `FakeOutput` pattern from
    `CabSoundEnginePresetTests.cs`.)

- [ ] **Step 2: Run** the suite → fails to compile.

- [ ] **Step 3: Implement.** `IsRisky(group, value, limit)`: backbox → false; limit null → `value is < 60`; else
  index of `value` in `ProtectiveOrder` greater than index of `limit.Cut`. `CalibrationChangedByHand` =
  `CalibratedOn is not null && CalibratedValues != Calibration`. `State` passes `Calibrating: false` for now (Task 4).
  Update the three App callers to pass `state.ExciterLimit` (`PresetsView` and `LowCutPicker` have the state at hand;
  `MenuWindow.Value` has `s`).

- [ ] **Step 4: Run** the suite → `Failed: 0`; `dotnet build src\CabSound.App` → 0 errors.

- [ ] **Step 5: Commit** `feat: calibration date, exciter limit and the rattle rule that uses it`.

---

### Task 4: Calibration mode in the engine

**Files:**
- Modify: `src/CabSound.Core/EqApoFile.cs`, `src/CabSound.Core/CabSoundEngine.cs`
- Test: `tests/CabSound.Core.Tests/EqApoFileTests.cs` (existing), `tests/CabSound.Core.Tests/CabSoundEngineCalibrationTests.cs`

**Interfaces:**
- Consumes: Task 3's data fields and `EngineState` parameters.
- Produces:
  ```csharp
  // EqApoFile: levels written exactly as given (each clamped to at most 0), backbox with two 90 Hz cuts,
  // exciters with exciterCut, the 250 Hz dip and jack swap from sound, never a SUB block.
  public static string BuildCalibration(GroupLevels written, int? exciterCut, SoundSettings sound);

  // CabSoundEngine
  public const string PopperRow = "PinUP Popper";
  public bool Calibrating { get; private set; }
  public bool TableRunning { get; }                       // CurrentTable is neither SystemRow nor PopperRow
  public bool BeginCalibration();                         // false (and nothing changes) when TableRunning
  public void SetCalibrationTrial(GroupLevels trial, int? exciterCut);   // writes the file at once
  public void SetCalibrationVolume(int percent);          // clamped 0..100, output.SetVolume at once
  public void EndCalibration(GroupLevels? apply, DateOnly today, long nowMs);
  public void SaveExciterLimit(int? cut, DateOnly today, long nowMs);
  ```
  Written level in calibration mode = `trial − data.SsfBoostLimitDb` per group.

- [ ] **Step 1: Write the failing tests:**
  - `BuildCalibration_WritesLevelsAsGiven`: `written (Backglass -6, Rear -11, Front -9, Sub 0)`, `exciterCut null`, default sound →
    exact text: header + `Stage: post-mix`; `Channel: L R` with two `Filter: ON HP Fc 90 Hz`, the dip line, `Preamp: -6 dB`;
    `Channel: RL RR` … `Preamp: -9 dB`; `Channel: SL SR` … `Preamp: -11 dB`; no `SUB`.
  - `BuildCalibration_ExciterCut`: `exciterCut 60` → exciter groups have one `Filter: ON HP Fc 60 Hz`, backbox still two 90;
    `exciterCut 0` → no HP line on the exciter groups.
  - `BuildCalibration_NeverAboveZero`: `written (4, 0, 2, 0)` → `Preamp: 0 dB` for backbox and front.
  - `BuildCalibration_KeepsDipAndJackSwap`: `Dip250 false` → no dip line; `JacksSwapped true` → swap lines last.
  - `Begin_RefusedWhileATableRuns`: after `TableChanged("VP.Some Table", 0)` → `BeginCalibration()` false, `Calibrating` false,
    nothing written. For `System` and `PinUP Popper` → true.
  - `Begin_WritesFlatFileAndVolume10`: after Begin, the last `WriteInclude` text equals
    `BuildCalibration((-6, -6, -6, 0), null, sound)` (boost limit 6) and the last `SetVolume` is 10.
  - `Trial_IsWrittenAtOnce`: `SetCalibrationTrial((Backglass -3, Rear -5, Front 0, Sub 0), 60)` → file has backbox −9, front (RL RR) −6, rear (SL SR) −11 and the 60 Hz cut on both exciter groups.
  - `LimitCheckTrial_NeverAboveZero` (Review Focus 3): calibration `(Backglass 10, Rear 0, Front 4)`; trial =
    `calibration − 10 + 6` = `(Backglass 6, Rear -4, Front 0)` → written backbox 0, rear −10, front −6; a trial of `(16, 6, 10, 0)` → every `Preamp` ≤ 0.
  - `KeysAndMenuDoNothingWhileCalibrating`: `Handle(CabAction.TableUp…)`, `Handle(CabAction.FrontUp…)`,
    `ApplyMenu(new MenuEffect(MenuRow.Backbox, +1, …))` → no `SetVolume`, no `ShowPopup`, no data change, `Tick` writes nothing.
  - `Cancel_RestoresFileAndVolume`: `EndCalibration(null, …)` → last `WriteInclude` equals the normal file for the
    current table, last `SetVolume` equals the table's volume × global; `Calibration`, `CalibratedOn` unchanged; no `SaveData`.
  - `Apply_SavesValuesDateAndUndoPoint`: `EndCalibration((Backglass -3, Rear -2, Front 0, Sub 99), new DateOnly(2026, 11, 12), 0)`
    → `State.Calibration` = `(-3, -2, 0, <old Sub>)`; `CalibratedOn "2026-11-12"`; `CalibrationChangedByHand` false;
    `State.CanUndo` true; `Tick` after the write delay saves data; `Undo` brings the old calibration back.
  - `TableStart_EndsCalibration`: Begin, then `TableChanged("VP.Some Table", 0)` → `Calibrating` false, normal file and
    that table's volume written.
  - `Flush_WhileCalibrating_WritesTheNormalState` (Review Focus 2): Begin, trial, `Flush()` → last `WriteInclude` is the
    normal file, `Calibrating` false, last `SetVolume` is the table volume.
  - `EndWithoutBegin_DoesNothing`; `BeginTwice_SecondReturnsTrueAndKeepsTheTrial`.
  - `SaveExciterLimit_StoresCutAndDate`: `SaveExciterLimit(60, new DateOnly(2026, 11, 12), 0)` → `State.ExciterLimit`
    = `new ExciterLimit(60, "2026-11-12")`, data saved on the next due `Tick`; works with `cut: null`.
  - `State_Calibrating_IsTrueBetweenBeginAndEnd`.

- [ ] **Step 2: Run** `--filter "EqApoFileTests|CabSoundEngineCalibrationTests"` → fails to compile.

- [ ] **Step 3: Implement.** `Include()` returns the calibration text while `Calibrating`. `Handle` and `ApplyMenu`
  return at once while `Calibrating`. `TableChanged`: if the new key is a table, set `Calibrating = false` first.
  `Flush`: set `Calibrating = false` and `ApplyVolume()` before writing. `EndCalibration(apply)`: when `apply` is
  given, `SaveSettingsUndoPoint()`, then set `Calibration` (old `Sub` kept, values clamped −30..+10 as `SetCalibration`),
  `CalibratedOn = today.ToString("yyyy-MM-dd")`, `CalibratedValues`; `_writes.DataChanged`; always `ApplyVolume()` and
  `output.WriteInclude(Include())`. `Snapshot()` already carries `data`'s new fields.

- [ ] **Step 4: Run** the suite → `Failed: 0`.

- [ ] **Step 5: Commit** `feat: calibration mode in the engine`.

---

### Task 5: CalibrationWizard (state machine)

**Files:**
- Create: `src/CabSound.Core/CalibrationWizard.cs`, `src/CabSound.Core/CalibrationPlay.cs`
- Test: `tests/CabSound.Core.Tests/CalibrationWizardTests.cs`

**Interfaces:**
- Consumes: `CalibrationMath` (Task 2).
- Produces:
  ```csharp
  /// What should sound now, and the software state for it. LowNoise false = level noise.
  public sealed record CalibrationPlay(int[] Channels, bool LowNoise, GroupLevels Trial, int? ExciterCut)
  {
      public bool Equals(CalibrationPlay? other);   // by value, Channels compared element by element
  }

  public enum WizardStep { Prepare, Loudness, BackboxKnob, RearKnob, FineTrim, Check, LeftRight, Done }

  public sealed class CalibrationWizard(GroupLevels oldCalibration)
  {
      public WizardStep Step { get; }
      public CalibrationPlay? Playing { get; }     // null = silence
      public string Instruction { get; }           // the step's text (spec "Wizard steps"), with its numbers filled in
      public string Prompt { get; }                // which reading is asked now, e.g. "Backbox, round 2 of 3"; "" = none
      public string? Hint { get; }                 // why the last entry was refused, or the step's verdict
      public bool CanNext { get; }
      public bool CanBack { get; }                 // false on Prepare
      public IReadOnlyList<string> Choices { get; } // extra buttons: "Retry", "Keep the new values", "Keep the old values", "Skip"
      public GroupLevels? Result { get; }          // new calibration, from Check on
      public GroupLevels? ToApply { get; }         // only on Done; null there = "keep the old values"
      public IReadOnlyList<string> LogLines { get; } // every accepted reading and every verdict, in order

      public bool Enter(string? text);             // a typed reading; false = refused (see Hint)
      public void Next();
      public void Back();
      public void Choose(string choice);           // one of Choices
  }
  ```
  Trial values: steps Loudness to FineTrim use `(0, 0, 0, 0)`; Check and LeftRight use `Result`.
  Channels: backbox `[0, 1]`, front `[4, 5]`, rear `[6, 7]`; LeftRight order `[0] [1] [4] [5] [6] [7]`.

- [ ] **Step 1: Write the failing tests** (helper `Wizard()` = `new CalibrationWizard(new GroupLevels(-12, 0, 0, 0))`;
  helper `ToFineTrim(w)` enters room 40, reference 75, backbox knob 75, rear knob 75):
  - `Prepare_AsksTheRoomReading_NothingPlays`: `Playing` null, `CanNext` false, `CanBack` false; `Enter("40")` → `CanNext` true.
  - `Loudness_PlaysFrontExciters_Flat`: `Playing` = `new CalibrationPlay([4, 5], false, new GroupLevels(0, 0, 0, 0), null)`.
  - `Loudness_Refuses` theory: `"64.9"` → hint contains "louder"; `"85.1"` → "quieter"; room 60 then `"69"` → "above the room"; `"abc"` → hint, `CanNext` false.
  - `Loudness_Accepts65And85`.
  - `BackboxKnob_PlaysBackbox_InstructionNamesSpeakerAndTheReference`: `Playing.Channels` `[0, 1]`; `Instruction` contains
    "Speaker" and "75". `RearKnob`: `[6, 7]`, "Back volume".
  - `Knob_Verdicts` theory (reference 75): `"73"` → hint contains "good"; `"71.9"` → "software does the rest";
    `"64.9"` → "Front volume"; all three leave `CanNext` true.
  - `FineTrim_NineReadings_FrontBackboxRearThreeTimes`: the sequence of `Playing.Channels` is
    `[4,5] [0,1] [6,7]` × 3; `Prompt` says "round 1 of 3" … ; each `Enter` moves to the next group; after nine,
    `Playing` null and `CanNext` true.
  - `FineTrim_SpreadOverTwo_AsksOneExtraRound`: front readings 75, 75, 78 → after nine, `CanNext` false, hint mentions
    one more round, three more readings asked ("round 4"); then front 75 → passes (the 78 is dropped).
  - `FineTrim_StillSpread_OffersRetryOnly`: after the extra round still > 2 → `Choices` = `["Retry"]`, `CanNext` false;
    `Choose("Retry")` → back at reading 1 of round 1, no readings kept.
  - `Check_ShowsOldAndNew_PlaysWithNewTrial`: fine trim medians front 75 / backbox 78 / rear 77 → `Result` =
    `(Backglass -3, Rear -2, Front 0, Sub 0)`; `Instruction` contains "-12" and "-3"; `Playing.Trial == Result`; three readings
    asked in order front, backbox, rear.
  - `Check_Pass_GoesOn`: readings within 2 → `CanNext` true, `Next()` → `LeftRight`.
  - `Check_Fail_CorrectsOnceAndChecksAgain`: readings 75 / 78 / 75 → `Result` changes by `CalibrationMath.Correct`, three new
    readings asked, hint says "corrected".
  - `Check_SecondFail_OffersKeepNewOrOld`: `Choices` = `["Keep the new values", "Keep the old values"]`; "new" → continues
    with `Result`; "old" → `Step == Done`, `ToApply` null.
  - `LeftRight_SixSpeakersInOrder_ShowsDifferences`: channels `[0] [1] [4] [5] [6] [7]`; readings 70, 70, 72.5, 70, 70, 71 →
    hint contains "Front exciters: left 2.5 dB louder than right", "Backbox: even", "Rear exciters: even"
    (right louder → "right 2.0 dB louder than left").
  - `LeftRight_ReadingNearTheRoom_HintsUnreliable`: room 40, reading 49 → accepted, hint contains "unreliable".
  - `LeftRight_Skip`: `Choices` contains "Skip"; `Choose("Skip")` → `Done`.
  - `Done_ToApplyIsTheResult_NothingPlays`.
  - `ToApply_IsNullBeforeDone`.
  - `Back_ClearsLaterReadings` (Review Focus 4): go to FineTrim, enter two readings, `Back()` to RearKnob, `Next()` →
    FineTrim starts again at reading 1 of round 1; `Back()` twice from Loudness-accepted state re-asks the reference and
    the knob steps show the new reference.
  - `Enter_WhenNoReadingIsAsked_ReturnsFalse` (Done step) and `Next_WhenCannot_DoesNothing`.
  - `LogLines_HoldEveryAcceptedReadingAndTheResult`.

- [ ] **Step 2: Run** `--filter CalibrationWizardTests` → fails to compile.

- [ ] **Step 3: Implement.** Keep the readings per step in fields that `Back` and "Retry" clear for the step being left
  and all later steps. `Instruction` texts: copy the wording of the spec's "Wizard steps" (meter on A-weighting and Slow,
  playing position, head height, same spot; "Turn Speaker on the amp until the meter shows about <reference>"; Done text
  verbatim from the spec). Numbers with one decimal, calibration values as `+0;-0;0`.

- [ ] **Step 4: Run** → pass; whole suite `Failed: 0`.

- [ ] **Step 5: Commit** `feat: calibration wizard steps`.

---

### Task 6: ExciterLimitCheck (state machine)

**Files:**
- Create: `src/CabSound.Core/ExciterLimitCheck.cs`
- Test: `tests/CabSound.Core.Tests/ExciterLimitCheckTests.cs`

**Interfaces:**
- Consumes: `CalibrationPlay` (Task 5), `LowCutChoices.ProtectiveOrder`, `LowCutChoices.CabinetLabel` (Task 3 / existing).
- Produces:
  ```csharp
  public enum LimitStep { Prepare, Front, Rear, Result }

  public sealed class ExciterLimitCheck(GroupLevels calibration, int boostLimitDb)
  {
      public LimitStep Step { get; }
      public CalibrationPlay? Playing { get; }
      public string Instruction { get; }
      public int? Cut { get; }                 // the cut being judged (Front / Rear steps)
      public int? FrontLimit { get; }          // valid once Front is done
      public int? RearLimit { get; }           // valid on Result
      public int? CabinetLimit { get; }        // valid on Result: the more protective of the two
      public bool RattlesAtSafest { get; }     // Rattle was pressed at 150 Hz in either group
      public string ResultText { get; }        // "Lowest clean exciter cut: 60 Hz (front 60 Hz, rear 50 Hz)"
      public void Next();                      // Prepare → Front
      public void Clean();
      public void Rattle();
  }
  ```
  Trial in every step = `calibration − highest of (Backglass, Rear, Front) + boostLimitDb` per group (Sub 0).
  Prepare plays level noise on `[4, 5]` with `ExciterCut null`; Front plays low noise on `[4, 5]`, Rear on `[6, 7]`,
  both with `ExciterCut = Cut`.

- [ ] **Step 1: Write the failing tests** (helper `Check()` = calibration `(Backglass -3, Rear -2, Front 0, Sub 0)`, boost 6):
  - `Prepare_PlaysLevelNoiseOnFrontExciters`: `Playing` = `new CalibrationPlay([4, 5], false, new GroupLevels(3, 4, 6, 0), null)`;
    `Instruction` contains "Shaker volume".
  - `Trial_WithHandCalibrationAboveZero`: calibration `(10, 0, 4, 0)` → trial `(6, -4, 0, 0)`.
  - `Front_StartsAt150_StepsDownOnClean`: after `Next()`: `Step Front`, `Cut 150`, `Playing` low noise on `[4, 5]` with
    `ExciterCut 150`; `Clean()` × 7 walks `120, null, 90, 60, 50, 40, 0`.
  - `Rattle_InTheMiddle_LimitIsTheStepBefore`: Clean down to 50, `Rattle()` → `FrontLimit 60`, `Step Rear`, `Cut 150`,
    `Playing.Channels [6, 7]`.
  - `Rattle_At150_LimitIs150_AndFlagged`: `FrontLimit 150`, `RattlesAtSafest` true; `ResultText` (after Rear) contains
    "even the safest cut rattles".
  - `CleanAllTheWay_LimitIsOff`: eight `Clean()` → `FrontLimit 0`, step Rear.
  - `Rattle_AtTwoNineties_LimitIs120`; `Rattle_At90_LimitIsTwoNineties` (`FrontLimit` null, and the group is done:
    use `Step == Rear` to tell "done with null" from "not done").
  - `CabinetLimit_IsTheMoreProtective`: front 60, rear 90 → 90; front null (two 90), rear 90 → null; front 0, rear 0 → 0.
  - `Result_NothingPlays_TextNamesAllThree`: `Playing` null; `ResultText` ==
    `"Lowest clean exciter cut: 90 Hz (front 60 Hz, rear 90 Hz)"`; labels via `LowCutChoices.CabinetLabel`
    ("Two 90 Hz cuts (original)", "Off").
  - `CleanAndRattle_OutsideFrontAndRear_DoNothing`.

- [ ] **Step 2: Run** `--filter ExciterLimitCheckTests` → fails to compile.

- [ ] **Step 3: Implement.** Instruction texts from the spec's "Exciter limit check" (Prepare: turn Shaker volume down and
  note its position, loud and low on purpose, set the slider to the loudest you ever play; Result: put Shaker volume back).

- [ ] **Step 4: Run** → pass; whole suite `Failed: 0`.

- [ ] **Step 5: Commit** `feat: exciter limit check steps`.

---

### Task 7: NoisePlayer (Platform) and the Probe uses it

**Files:**
- Create: `src/CabSound.Platform/SamplePlayback.cs`, `src/CabSound.Platform/NoisePlayer.cs`
- Modify: `tools/CabSound.Probe/ToneTest.cs` (remove its private `ChannelMask` and `ToneProvider`; use the moved ones)
- Modify: `tools/CabSound.Probe/Program.cs` (new mode `noise`)

**Interfaces:**
- Consumes: `BandNoise` (Task 1), `AudioDevice.Find(string? id, string nameHint)` (existing).
- Produces:
  ```csharp
  // SamplePlayback.cs: moved from the Probe, unchanged in behaviour, now public
  public static class SamplePlayback
  {
      public const int Mask71 = 0x63F;
      public static int ChannelMask(WaveFormat format);
      /// null = usable; else why not ("not a 7.1 layout", "mix format isn't 32-bit float").
      public static string? Problem(WaveFormat format);
  }
  public sealed class SampleProvider(Func<float[], int, int, int> read, WaveFormat format) : IWaveProvider;

  // NoisePlayer.cs
  public sealed class NoisePlayer(string? deviceId, string deviceName) : IDisposable
  {
      /// Stops what plays and starts this source. source gets (sampleRate, channels) of the card's mix format.
      /// Returns null when playing, else the reason it could not start (card not found, SamplePlayback.Problem, exception text).
      public string? Play(Func<int, int, Func<float[], int, int, int>> source);
      public void Stop();
      public event Action<string>? Failed;     // playback stopped by an error after it started (WasapiOut.PlaybackStopped with an exception)
  }
  ```

- [ ] **Step 1: Move** `ChannelMask` and `ToneProvider` (renamed `SampleProvider`) to `SamplePlayback.cs`; change
  `ToneTest.Play` to use `SamplePlayback.Problem` (it keeps printing the device line and the reason). No behaviour change.

- [ ] **Step 2: Implement `NoisePlayer`.** `WasapiOut(device, AudioClientShareMode.Shared, true, 100)` as the Probe does;
  `Play` disposes the previous output first; all exceptions from NAudio are caught and returned / raised as text.

- [ ] **Step 3: Add Probe mode** `noise level|low backbox|front|rear [seconds]` (default 5 s): plays `BandNoise.Level` /
  `BandNoise.Low` on that group through `NoisePlayer` on the card found with hint "USB", prints the reason when it cannot.

- [ ] **Step 4: Verify.** `dotnet build tools\CabSound.Probe` and `dotnet build src\CabSound.App` → 0 errors, 0 warnings;
  suite `Failed: 0`. Do **not** run the `noise` mode here: it makes sound on the cabinet; it is cabinet check 0 in Task 10.

- [ ] **Step 5: Commit** `feat: noise player in Platform; Probe noise mode`.

---

### Task 8: Calibration wizard window and the Calibration tab

**Files:**
- Create: `src/CabSound.App/CalibrationWizardWindow.cs`, `src/CabSound.App/CalibrationSession.cs`
- Modify: `src/CabSound.App/CalibrationView.cs`, `src/CabSound.App/MainWindow.cs` (pass the open window's needs)
- Modify: `src/CabSound.Core/CalibrationWizard.cs` only if the window needs a value the state machine does not expose
  (add it with a test, never compute it in the window)

**Interfaces:**
- Consumes: `CalibrationWizard`, `CalibrationPlay` (Task 5); engine calibration methods (Task 4); `NoisePlayer` (Task 7);
  `EqApoCheck.Status(string deviceId)` and `EqApoHealth.Warning`; `Workers.Run`; `SafeFileWriter.Backup(Paths.DataFile, Paths.Backups, DateTime.Now)`.
- Produces:
  ```csharp
  /// Shared by both windows: start checks, calibration mode on/off, playing a CalibrationPlay, the volume slider.
  public sealed class CalibrationSession(Workers workers, EngineState state) : IDisposable
  {
      public static string? CannotStart(EngineState state);   // null = can start; else the sentence to show
      public static bool IsOpen { get; }                       // one calibration window at a time
      public string? Start();                                  // BeginCalibration on the engine thread; null = started
      public void Play(CalibrationPlay? play);                 // trial to the engine, then the noise (null = stop)
      public void SetVolume(int percent);
      public void End(GroupLevels? apply);                     // stop noise, EndCalibration, IsOpen = false
      public event Action<string>? Stopped;                    // table started, or playback failed: the reason
      public void OnState(EngineState state);                  // called from CalibrationView.ShowState
  }
  public sealed class CalibrationWizardWindow : Window { public CalibrationWizardWindow(CalibrationSession session, EngineState state); }
  ```

- [ ] **Step 1: `CalibrationSession`.**
  - `CannotStart`: `state.Table` is a table → "Close the table first: calibration needs the cabinet quiet.";
    `state.SoundCardId` null or `AudioDevice.Find` fails → "Sound card not found (Sound tab).";
    `EqApoCheck.Status` not `Active` → `EqApoHealth.Warning(status)`; `IsOpen` → "A calibration window is already open."
  - `Play`: `workers.Run((e, _) => e.SetCalibrationTrial(play.Trial, play.ExciterCut))`, then
    `NoisePlayer.Play((rate, ch) => (play.LowNoise ? BandNoise.Low(rate, ch, play.Channels) : BandNoise.Level(rate, ch, play.Channels)).Read)`.
    Same `play` as the one already playing → nothing (no restart, no new fade).
  - `OnState`: `state.Calibrating` false while started and not ending → stop the noise, raise `Stopped("A table started…")`.
  - `NoisePlayer.Failed` and a non-null return of `Play` → `End(null)` then `Stopped(reason)`.
  - `End(apply)` with values: `SafeFileWriter.Backup(...)` first, log the path; then
    `workers.Run((e, now) => e.EndCalibration(apply, DateOnly.FromDateTime(DateTime.Now), now))`.

- [ ] **Step 2: `CalibrationWizardWindow`.** One column, in the style of `AmpGuideWindow`: step title ("Step 3 of 8"),
  `Instruction` (wrapping), `Prompt`, one reading `TextBox` (Enter = `wizard.Enter(text)`; on true clear the box),
  `Hint` (orange when the last entry was refused), the volume slider (0–100, starts at 10, visible on every step, calls
  `session.SetVolume`), buttons for `Choices`, then Back / Next / Cancel; on Done, Next reads "Apply" and a second
  button "Find the exciter limit…" appears (wired in Task 9). After every wizard call: refresh the texts and
  `session.Play(wizard.Playing)`. Closing the window by any route = Cancel (`session.End(null)`), except after Apply.
  On Apply: write `wizard.LogLines` and the slider's value ("Wizard volume: 35") to `Log.Write`, `session.End(wizard.ToApply)` (when `ToApply` is null: `End(null)`).
  `session.Stopped` → close the window and show the reason in a message box owned by the main window.
  The window is not topmost and does not use the overlay code.

- [ ] **Step 3: `CalibrationView`.** Above the sliders: button "Calibrate with a phone meter…" and (Task 9) "Find the
  exciter limit…"; under them the status lines from the spec: "Calibrated with a phone meter on 2026-11-12" +
  " (changed by hand since)" when `s.CalibrationChangedByHand`, or "Not calibrated with a meter yet"; exciter line in
  Task 9. Click: `CalibrationSession.CannotStart(state)` → message box with the sentence, or open the window
  (`Owner = Window.GetWindow(this)`). `ShowState` forwards the state to the open session (`OnState`).

- [ ] **Step 4: Verify.** `dotnet build src\CabSound.App` → 0 errors, 0 warnings; suite `Failed: 0`. Start the built
  `CabSound.exe` from the build output is **not** done here (it would take over the cabinet's keys and files next to a
  running CabSound); the window is checked on the cabinet in Task 10.

- [ ] **Step 5: Commit** `feat: calibration wizard window`.

---

### Task 9: Exciter limit window

**Files:**
- Create: `src/CabSound.App/ExciterLimitWindow.cs`
- Modify: `src/CabSound.App/CalibrationView.cs`, `src/CabSound.App/CalibrationWizardWindow.cs` (the Done button)

**Interfaces:**
- Consumes: `ExciterLimitCheck` (Task 6), `CalibrationSession` (Task 8), `CabSoundEngine.SaveExciterLimit` (Task 4),
  `LowCutChoices.CabinetLabel`.
- Produces: `public sealed class ExciterLimitWindow : Window { public ExciterLimitWindow(CalibrationSession session, EngineState state); }`

- [ ] **Step 1: Implement the window.** Same layout as the wizard window: `Instruction`, on Front / Rear the current cut
  as "Exciter low cut now: 120 Hz" (`CabinetLabel(check.Cut)`), buttons **Clean**, **Rattle**, **Play again** (stops and
  restarts the same `Playing`, so it fades in again: `session.Play(null)` then `session.Play(check.Playing)`), the volume
  slider (starts at 10), Next on Prepare, on Result `ResultText` + **Save** and Cancel.
  Save: `workers.Run((e, now) => e.SaveExciterLimit(check.CabinetLimit, DateOnly.FromDateTime(DateTime.Now), now))`,
  log `ResultText`, then `session.End(null)` (the calibration itself is not changed). Closing = Cancel.

- [ ] **Step 2: `CalibrationView`.** Second button "Find the exciter limit…" (same start check as Task 8) and the line
  "Lowest clean exciter cut: 60 Hz (2026-11-12)" from `s.ExciterLimit`, or "Exciter limit not measured yet".

- [ ] **Step 3: Wizard Done button** "Find the exciter limit…": applies as Apply does, closes the wizard, and opens the
  limit window once the state with `Calibrating == false` has arrived (so the new session starts from the applied calibration).

- [ ] **Step 4: Verify.** `dotnet build src\CabSound.App` → 0 errors, 0 warnings; suite `Failed: 0`.

- [ ] **Step 5: Commit** `feat: exciter limit window`.

---

### Task 10: Docs, review, hand-over for the cabinet checks

**Files:**
- Modify: `HANDOFF.md`, `PLAN.md`, `CLAUDE.md` (test count, Layout lines for the new Core / Platform / App pieces)

- [ ] **Step 1:** Run `dotnet test tests\CabSound.Core.Tests` → note the count; `dotnet build` of App and Probe → 0 warnings.
- [ ] **Step 2:** Whole-change review (superpowers:requesting-code-review) against the spec and this plan's Review Focus;
  fix Critical and Important findings test-first; list deferred minors in `HANDOFF.md`.
- [ ] **Step 3:** Update the three docs. `HANDOFF.md` gets the spec's "Cabinet checks (owner)" list, preceded by check 0:
  "Probe `noise level front 5`: a soft hiss from the front exciters only".
- [ ] **Step 4:** Commit `docs: calibration wizard built; cabinet checks for the owner`.
- [ ] **Step 5:** **Ask the owner** before publishing (`publish-app.bat` replaces the running `App\CabSound.exe`; back up
  the exe, `CabSound.json` and `CabSound.txt` to `App\backups` first, as the earlier publishes did). Do not publish
  without the owner's OK.
