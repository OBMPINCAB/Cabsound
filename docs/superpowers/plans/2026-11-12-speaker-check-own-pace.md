# Speaker Check At The Owner's Pace + Turning Cabinet Windows Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The speaker check names each speaker and waits for the owner's mark and Next; the speaker check,
calibration wizard and exciter limit windows can be turned in 90° steps, dragged, and remember rotation + place.

**Architecture:** Part 1 changes the Core state machine `SpeakerCheck` (answers per speaker, explicit Next) and
the sound's timing; the window follows. Part 2 adds pure placement logic in Core (`ToolWindowLayout`, one data
field) and one App helper (`ToolWindowFrame`) that the three windows call.

**Tech Stack:** .NET 10, WPF (built-in Fluent theme), xUnit. No new packages.

**Spec:** `docs/superpowers/specs/2026-11-12-speaker-check-own-pace-design.md` (changes
`2026-11-12-speaker-check-design.md`; read both).

## Global Constraints

- TDD: Core tests first, see them fail, then the code. App code (windows, frame) is not unit-tested.
- Build clean: `dotnet build src\CabSound.App` and `dotnet build tools\CabSound.Probe` with 0 warnings.
- All tests: `dotnet test tests\CabSound.Core.Tests` → `Failed: 0` (758 before this plan).
- Match the existing style: C# 12 primary constructors/collection expressions, windows built in code (no XAML),
  XML doc summary on each public type, plain-word UI texts.
- No confirmation dialogs. Nothing moves to the next speaker by itself. Esc never closes the three windows.
- Order is fixed: `Speakers.All` (backbox left, backbox right, front left, front right, rear left, rear right).
- Sound: clacks 300 ms apart, 3 s gap before the repeat; word and −12 dBFS unchanged.
- Do not publish to `App\` and do not touch the owner's live files; publishing needs the owner's OK.
- One commit per task, message style `feat: …` / `docs: …`, ending with
  `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`.

## Review Focus

1. "Wrong place" with a place picked, then changed to "Right place": the old place must not reach the verdict (Task 1).
2. Stop on one speaker, then Next: the next speaker must play (Task 1).
3. Back from speaker 1 to Prepare, then Next: speaker 1 again with all marks kept (Task 1).
4. Saved window place on a screen that is gone: opens centred on the main screen, rotation kept (Task 4).
5. A hand-edited rotation that is not 0/90/180/270, and an old `CabSound.json` without the new field: upright,
   start-up not stopped (Task 4).

---

### Task 1: `SpeakerCheck` at the owner's pace (Core)

**Files:**
- Modify: `src/CabSound.Core/SpeakerCheck.cs`
- Test: `tests/CabSound.Core.Tests/SpeakerCheckTests.cs` (rewrite the tests that use `Heard`, the order, `Again(order)`)

**Interfaces:**
- Consumes: `Speakers.All`, `Speakers.Channel`, `SpeakerVerdict.From(IReadOnlyDictionary<Speaker, Speaker?>)` (unchanged).
- Produces:
  ```csharp
  public enum SpeakerMark { None, Right, Wrong, NotHeard }
  public SpeakerCheck(GroupLevels calibration)      // order = Speakers.All
  public SpeakerStep Step; public int Number; public Speaker Current; public GroupLevels Trial;  // as today
  public SpeakerMark Mark { get; }        // of Current; None outside Listen
  public Speaker? WrongPlace { get; }     // the place picked for Current; null unless Mark == Wrong and picked
  public bool CanGoNext { get; }          // Prepare: true. Listen: Right, NotHeard, or Wrong with a place. Result: false
  public bool Stopped { get; }            // Stop was pressed on this speaker
  public int[]? PlayingOn { get; }        // as today, and null while Stopped
  public void MarkRight(); public void MarkNotHeard();
  public void MarkWrong();                // keeps a place already picked for this speaker
  public void HeardAt(Speaker place);     // Mark = Wrong + the place; ignored when place == Current
  public void Stop(); public void Play(); // Stopped = true / false
  public void Next();                     // Prepare → Listen at speaker 1 (marks kept); Listen → next speaker or Result, only when CanGoNext
  public void Back();                     // previous speaker, its mark kept; at speaker 1 → Prepare, marks kept
  public void Again();                    // Result → new run: marks cleared, speaker 1
  public SpeakerVerdict? Verdict { get; } // Result only; Right = heard at its own place, NotHeard = null, Wrong = WrongPlace
  ```
  `Heard(...)` and the `order` parameters are removed. `Stopped` goes back to false whenever `Current` or `Step` changes.
  All marking methods do nothing outside Listen.

- [ ] **Step 1: Write the failing tests** (keep `StartsAtPrepare_PlayingBothBackboxSpeakers`,
  `Trial_IsTheCalibrationWithItsHighestGroupAtZero`; delete `Order_MustHoldEachSpeakerOnce`; replace the rest):

```csharp
private static SpeakerCheck Listening() { var c = new SpeakerCheck(Calibration); c.Next(); return c; }
private static void AllRight(SpeakerCheck c) { for (var i = 0; i < 6; i++) { c.MarkRight(); c.Next(); } }

[Fact] public void Next_StartsWithBackboxLeft_Unmarked()
{ var c = Listening(); Assert.Equal(SpeakerStep.Listen, c.Step); Assert.Equal(Speaker.BackboxLeft, c.Current);
  Assert.Equal(1, c.Number); Assert.Equal(SpeakerMark.None, c.Mark); Assert.False(c.CanGoNext);
  Assert.Equal([Speakers.Channel(Speaker.BackboxLeft)], c.PlayingOn); }

[Fact] public void Next_WithoutAMark_StaysOnTheSpeaker()
{ var c = Listening(); c.Next(); Assert.Equal(Speaker.BackboxLeft, c.Current); }

[Fact] public void Marking_DoesNotMoveOn_NextDoes()
{ var c = Listening(); c.MarkRight(); Assert.Equal(Speaker.BackboxLeft, c.Current); Assert.True(c.CanGoNext);
  c.Next(); Assert.Equal(Speaker.BackboxRight, c.Current); Assert.Equal(SpeakerMark.None, c.Mark); }

[Fact] public void OrderIsFixed()
{ var c = Listening(); var seen = new List<Speaker>();
  for (var i = 0; i < 6; i++) { seen.Add(c.Current); c.MarkRight(); c.Next(); }
  Assert.Equal(Speakers.All, seen); Assert.Equal(SpeakerStep.Result, c.Step); }

[Fact] public void WrongPlace_NeedsAPlace_AndNotItsOwn()
{ var c = Listening(); c.MarkWrong(); Assert.False(c.CanGoNext);
  c.HeardAt(Speaker.BackboxLeft); Assert.Null(c.WrongPlace); Assert.False(c.CanGoNext);
  c.HeardAt(Speaker.RearLeft); Assert.Equal(Speaker.RearLeft, c.WrongPlace); Assert.True(c.CanGoNext); }

[Fact] public void HeardAt_AlsoMarksWrong()
{ var c = Listening(); c.HeardAt(Speaker.RearLeft); Assert.Equal(SpeakerMark.Wrong, c.Mark); }

[Fact] public void AllRight_IsAllCorrect()
{ var c = Listening(); AllRight(c); Assert.Equal(VerdictKind.AllCorrect, c.Verdict!.Kind); }

[Fact] public void ExcitersHeardAtTheOtherEnd_IsFrontRearExchanged()
{ var c = Listening(); c.MarkRight(); c.Next(); c.MarkRight(); c.Next();
  c.HeardAt(Speaker.RearLeft); c.Next(); c.HeardAt(Speaker.RearRight); c.Next();
  c.HeardAt(Speaker.FrontLeft); c.Next(); c.HeardAt(Speaker.FrontRight); c.Next();
  Assert.Equal(VerdictKind.FrontRearExchanged, c.Verdict!.Kind); }

[Fact] public void NotHeard_ReachesTheVerdict()
{ var c = Listening(); c.MarkNotHeard(); c.Next(); for (var i = 0; i < 5; i++) { c.MarkRight(); c.Next(); }
  Assert.Equal(VerdictKind.NotHeard, c.Verdict!.Kind); }

[Fact] public void WrongThenRight_ForgetsThePlace()          // Review Focus 1
{ var c = Listening(); c.HeardAt(Speaker.RearLeft); c.MarkRight(); Assert.Null(c.WrongPlace);
  c.Next(); for (var i = 0; i < 5; i++) { c.MarkRight(); c.Next(); }
  Assert.Equal(VerdictKind.AllCorrect, c.Verdict!.Kind); }

[Fact] public void MarkWrongAgain_KeepsThePlace()
{ var c = Listening(); c.HeardAt(Speaker.RearLeft); c.MarkWrong(); Assert.Equal(Speaker.RearLeft, c.WrongPlace); }

[Fact] public void Stop_Silences_PlayRestarts_NextPlaysTheNextSpeaker()   // Review Focus 2
{ var c = Listening(); c.Stop(); Assert.True(c.Stopped); Assert.Null(c.PlayingOn);
  c.Play(); Assert.Equal([Speakers.Channel(Speaker.BackboxLeft)], c.PlayingOn);
  c.Stop(); c.MarkRight(); c.Next();
  Assert.False(c.Stopped); Assert.Equal([Speakers.Channel(Speaker.BackboxRight)], c.PlayingOn); }

[Fact] public void Back_ShowsTheEarlierSpeakerWithItsMark()
{ var c = Listening(); c.HeardAt(Speaker.RearLeft); c.Next(); c.Back();
  Assert.Equal(Speaker.BackboxLeft, c.Current); Assert.Equal(SpeakerMark.Wrong, c.Mark);
  Assert.Equal(Speaker.RearLeft, c.WrongPlace); Assert.True(c.CanGoNext); }

[Fact] public void Back_AtTheFirstSpeaker_ReturnsToPrepare_NextKeepsTheMarks()   // Review Focus 3
{ var c = Listening(); c.MarkNotHeard(); c.Back(); Assert.Equal(SpeakerStep.Prepare, c.Step);
  Assert.Equal(2, c.PlayingOn!.Length);
  c.Next(); Assert.Equal(Speaker.BackboxLeft, c.Current); Assert.Equal(SpeakerMark.NotHeard, c.Mark); }

[Fact] public void Marks_OutsideListen_DoNothing()
{ var c = new SpeakerCheck(Calibration); c.MarkRight(); c.HeardAt(Speaker.RearLeft); c.Stop();
  Assert.Equal(SpeakerStep.Prepare, c.Step); Assert.Equal(SpeakerMark.None, c.Mark); Assert.NotNull(c.PlayingOn); }

[Fact] public void Result_IsSilent_NextAndBackDoNothing()
{ var c = Listening(); AllRight(c); c.Next(); c.Back();
  Assert.Equal(SpeakerStep.Result, c.Step); Assert.Null(c.PlayingOn); Assert.False(c.CanGoNext); }

[Fact] public void Again_StartsANewRun_MarksGone()
{ var c = Listening(); AllRight(c); c.Again();
  Assert.Equal(SpeakerStep.Listen, c.Step); Assert.Equal(Speaker.BackboxLeft, c.Current); Assert.Equal(SpeakerMark.None, c.Mark); }

[Fact] public void Again_BeforeTheResult_DoesNothing()
{ var c = Listening(); c.MarkRight(); c.Next(); c.Again(); Assert.Equal(Speaker.BackboxRight, c.Current); }
```
  (`Calibration` = the fixture already in the file; remove `Order`, `Check()` becomes `new(Calibration)`, and
  `AnswerAllCorrect` becomes `AllRight`. `VerdictKind` = `AllCorrect, NotHeard, FrontRearExchanged, LeftRightCrossed, Other`.)

- [ ] **Step 2: Run** `dotnet test tests\CabSound.Core.Tests --filter FullyQualifiedName~SpeakerCheckTests` → compile errors (no `MarkRight`, …).
- [ ] **Step 3: Implement** the interface above in `SpeakerCheck.cs`. Keep one answer per speaker (mark + optional
  place); build the verdict's dictionary from it. Update the class summary (named speaker, fixed order, own pace).
  The App will not compile until Task 3: that is expected; run only the Core tests here.
- [ ] **Step 4: Run** the same filter → all pass. Then `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: speaker check at the owner's pace (steps)`.

### Task 2: slower test sound (Core)

**Files:**
- Modify: `src/CabSound.Core/SpeakerCheckSound.cs` (`Spacing = 0.30`, `Gap = 3.0`; summary: drop "never gives the answer away")
- Test: `tests/CabSound.Core.Tests/SpeakerCheckSoundTests.cs`

**Interfaces:** Produces: same constructor and `Read`; clack starts at 0, 0.30, 0.60 s; clacks end 0.62 s; word
starts 0.87 s; period = sound end + 3.0 s.

- [ ] **Step 1: Change the tests first** (helpers `Read` and `Max` in the file stay; the test word is 0.1 s, so
  the word is at 0.87–0.97 s and the period is 3.97 s; without a word the period is 3.62 s):

```csharp
// ThreeClacksThenSilenceThenWord (read 1.5 s)
Assert.True(Max(samples, 0, 0.02) > 0);
Assert.True(Max(samples, 0.30, 0.32) > 0);
Assert.True(Max(samples, 0.60, 0.62) > 0);
Assert.Equal(0, Max(samples, 0.03, 0.29));
Assert.Equal(0, Max(samples, 0.33, 0.59));
Assert.Equal(0, Max(samples, 0.63, 0.86));
Assert.True(Max(samples, 0.87, 0.97) > 0);

// RepeatsAfterTheGap (read 5 s)
Assert.Equal(0, Max(samples, 0.98, 3.96));
Assert.True(Max(samples, 3.97, 3.99) > 0);
```
  `PeakIsMinus12Dbfs`: read 1.5 s; clacks window `0, 0.63`, word window `0.87, 0.97`.
  `WithoutAWord_ClacksOnlyAndRepeats`: silence `0.63 … 3.61`, sound again at `3.62 … 3.64` (read 5 s).
  Other tests that read less than one period keep working; lengthen a read only where a test needs the repeat.
- [ ] **Step 2: Run** `--filter FullyQualifiedName~SpeakerCheckSoundTests` → the timing tests fail.
- [ ] **Step 3: Change the two constants.**
- [ ] **Step 4: Run** the filter → pass.
- [ ] **Step 5: Commit** `feat: slower speaker check sound`.

### Task 3: `SpeakerCheckWindow` step 2 (App)

**Files:**
- Modify: `src/CabSound.App/SpeakerCheckWindow.cs`

**Interfaces:** Consumes Task 1's `SpeakerCheck`. Produces: same constructor `(CalibrationSession, EngineState)`.

- [ ] **Step 1: Rebuild the Listen step** (spec sketch):
  - Title "Step 2 of 3: Listen to each speaker"; `_count` "Speaker n of 6".
  - Text: "This speaker plays until you press Next. Mark what you hear. Judge the place by the clacks; the word can be heard all over the cabinet."
  - Big line (FontSize 22, SemiBold): "Now playing: " + `Speakers.Name(Current)` + " (near you)" for the front
    exciters / " (near the backbox)" for the rear exciters.
  - Three `RadioButton`s in one group: "Right place" → `MarkRight`, "Wrong place" → `MarkWrong`, "Not heard" →
    `MarkNotHeard`. Refresh sets `IsChecked` from `_check.Mark` (all unchecked on `None`) under a `_showing` guard
    so setting them does not call the check again.
  - "Where did you hear it?" + the existing `_places` grid: visible only when `Mark == Wrong`. Place buttons call
    `HeardAt`; the button of `Current` is disabled; the picked one (`WrongPlace`) is shown bold.
  - Row: "Play again" (`_check.Play(); Play(force: true)`), "Stop" (`_check.Stop(); Refresh()`). Remove the "Not heard" button.
  - Bottom: Back, Next, Cancel. Next is visible in Prepare and Listen; `IsEnabled = _check.CanGoNext`.
  - Remove `Shuffled()`; `RunAgain` calls `_check.Again()`.
  - `Play`'s key adds `_check.Stopped` so Stop silences and Play again restarts.
  - Update the class summary.
- [ ] **Step 2: Build** `dotnet build src\CabSound.App` and `dotnet build tools\CabSound.Probe` → 0 warnings, 0 errors.
- [ ] **Step 3: Run** `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`.
- [ ] **Step 4: Commit** `feat: speaker check window names the speaker and waits for Next`.

### Task 4: window place and rotation (Core)

**Files:**
- Create: `src/CabSound.Core/ToolWindowLayout.cs`
- Modify: `src/CabSound.Core/CabSoundDataFile.cs` (record + field), `src/CabSound.Core/EngineState.cs` (field),
  `src/CabSound.Core/CabSoundEngine.cs` (save method; state mapping near line 412)
- Test: `tests/CabSound.Core.Tests/ToolWindowLayoutTests.cs` (new), `CabSoundDataFileTests.cs`,
  `CabSoundEngineCalibrationTests.cs`

**Interfaces:**
- Consumes: `MonitorInfo(string Name, int X, int Y, int Width, int Height, bool Primary)`.
- Produces:
  ```csharp
  /// Rotation 0/90/180/270; X, Y = the window's top-left on the desktop.
  public sealed record ToolWindowPlace(int Rotation, int X, int Y);
  // CabSoundData and EngineState: new last parameter `ToolWindowPlace? ToolWindow = null`
  public static class ToolWindowLayout
  {
      public static int Rotation(ToolWindowPlace? saved);          // saved rotation if 0/90/180/270, else 0
      public static int NextRotation(int rotation);                // +90, 270 → 0; anything else → 90 (as from 0)
      public static (int X, int Y) TopLeft(ToolWindowPlace? saved, int width, int height, IReadOnlyList<MonitorInfo> monitors);
      public static (int X, int Y) AfterTurn(int x, int y, int width, int height);
  }
  // CabSoundEngine
  public void SaveToolWindowPlace(ToolWindowPlace place, long nowMs);   // unchanged place → no DataChanged
  ```
  `TopLeft`: width/height = the window's outline as shown. The saved X, Y when the outline's centre lies on one of
  the monitors; otherwise centred on the primary monitor (the first one when none is primary; (0, 0) when the list
  is empty). `AfterTurn`: the new top-left when a width × height outline becomes height × width around the same centre.

- [ ] **Step 1: Write the failing tests**

```csharp
private static readonly MonitorInfo Desk = new("desk", 0, 0, 1920, 1080, true);
private static readonly MonitorInfo Playfield = new("pf", 1920, 0, 3840, 2160, false);

[Theory] [InlineData(0, 90)] [InlineData(90, 180)] [InlineData(180, 270)] [InlineData(270, 0)] [InlineData(45, 90)]
public void NextRotation_StepsBy90(int from, int to) => Assert.Equal(to, ToolWindowLayout.NextRotation(from));

[Fact] public void Rotation_NeverSetOrOdd_IsUpright()                     // Review Focus 5
{ Assert.Equal(0, ToolWindowLayout.Rotation(null)); Assert.Equal(0, ToolWindowLayout.Rotation(new(45, 0, 0)));
  Assert.Equal(270, ToolWindowLayout.Rotation(new(270, 0, 0))); }

[Fact] public void TopLeft_NeverSet_CentresOnThePrimary()
  => Assert.Equal((640, 340), ToolWindowLayout.TopLeft(null, 640, 400, [Playfield, Desk]));

[Fact] public void TopLeft_SavedOnAScreen_IsKept()
  => Assert.Equal((2500, 300), ToolWindowLayout.TopLeft(new(90, 2500, 300), 400, 640, [Desk, Playfield]));

[Fact] public void TopLeft_SavedScreenGone_CentresOnThePrimary()            // Review Focus 4
  => Assert.Equal((760, 220), ToolWindowLayout.TopLeft(new(90, 2500, 300), 400, 640, [Desk]));

[Fact] public void TopLeft_NoPrimary_UsesTheFirst_NoMonitors_IsZero()
{ Assert.Equal((1920 + 1600, 880), ToolWindowLayout.TopLeft(null, 640, 400, [Playfield]));
  Assert.Equal((0, 0), ToolWindowLayout.TopLeft(null, 640, 400, [])); }

[Fact] public void AfterTurn_KeepsTheCentre()
  => Assert.Equal((220, 80), ToolWindowLayout.AfterTurn(100, 200, 640, 400));   // centre (420, 400)
```
  `CabSoundDataFileTests`: a file with `ToolWindow` set round-trips; a JSON text without `"ToolWindow"` loads with
  `ToolWindow == null` (Review Focus 5; follow the file's existing "older file" test).
  `CabSoundEngineCalibrationTests` (next to the `SaveSpeakerCheck` tests, same fixture):
  `SaveToolWindowPlace_IsInTheStateAndSaved` (state shows the place; the fixture's "data changed / saved" check as
  the `SaveSpeakerCheck` test does it) and `SaveToolWindowPlace_SamePlace_DoesNotSaveAgain`.
- [ ] **Step 2: Run** `--filter "FullyQualifiedName~ToolWindow"` → compile errors.
- [ ] **Step 3: Implement** the record, the two fields, `ToolWindowLayout`, the engine method and the state mapping.
- [ ] **Step 4: Run** `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`.
- [ ] **Step 5: Commit** `feat: place and rotation for the cabinet windows (data, layout, engine)`.

### Task 5: `ToolWindowFrame` and the three windows (App)

**Files:**
- Create: `src/CabSound.App/ToolWindowFrame.cs`
- Modify: `src/CabSound.App/SpeakerCheckWindow.cs`, `CalibrationWizardWindow.cs`, `ExciterLimitWindow.cs`,
  `SoundView.cs` (line ~120), `CalibrationView.cs` (lines ~92, ~100)

**Interfaces:**
- Consumes: Task 4's `ToolWindowPlace`, `ToolWindowLayout`, `engine.SaveToolWindowPlace`, `EngineState.ToolWindow`;
  `Monitors.All()`; the views' `_workers.Run((e, now) => …)`.
- Produces:
  ```csharp
  public static class ToolWindowFrame
  {
      /// Borderless window with its own bar (title, Rotate, X); bar + content turn together.
      public static void Attach(Window window, FrameworkElement content, ToolWindowPlace? saved, Action<ToolWindowPlace> save);
  }
  ```
  The three windows get two more constructor parameters `(…, ToolWindowPlace? place, Action<ToolWindowPlace> savePlace)`
  and end their constructor with `ToolWindowFrame.Attach(this, panel, place, savePlace)` instead of `Content = panel`,
  `Width = 640`, `SizeToContent`, `WindowStartupLocation`.

- [ ] **Step 1: Write `ToolWindowFrame.Attach`:**
  - Window: `WindowStyle.None`, `ResizeMode.NoResize`, `SizeToContent.WidthAndHeight`,
    `WindowStartupLocation.Manual`, `ShowInTaskbar` unchanged.
  - Root: `Border` (1 px, the theme's control border brush) → `DockPanel` 640 wide: the bar docked on top, then `content`.
  - Bar: the window's `Title` (left, SemiBold), buttons "Rotate" and "X" (right). `MouseLeftButtonDown` on the bar
    (not on its buttons) → `window.DragMove()`. X → `window.Close()` (the windows' `OnClosed` already does what
    Cancel does). No key handling: Esc still does nothing.
  - Rotation: `root.LayoutTransform = new RotateTransform(rotation)`, starting at `ToolWindowLayout.Rotation(saved)`.
  - On `Loaded`: `(Left, Top) = ToolWindowLayout.TopLeft(saved, (int)ActualWidth, (int)ActualHeight, Monitors.All())`.
  - Rotate click: remember `Left, Top, ActualWidth, ActualHeight`; `rotation = NextRotation(rotation)`; set the
    transform; `(Left, Top) = ToolWindowLayout.AfterTurn(…)` with the remembered values.
  - On `Closed`: `save(new ToolWindowPlace(rotation, (int)Left, (int)Top))`.
  - Comment the known limit: place is in WPF units = pixels at 100 % Windows scaling (the cabinet's setting).
- [ ] **Step 2: Use it in the three windows**; the views pass `s.ToolWindow` (`started.State.ToolWindow` on the
  Calibration tab) and `p => _workers.Run((e, now) => e.SaveToolWindowPlace(p, now))`. Keep `Owner` as today.
- [ ] **Step 3: Build** App and Probe → 0 warnings. `dotnet test tests\CabSound.Core.Tests` → `Failed: 0`.
- [ ] **Step 4: Start the built App once on this PC only if no table runs and CabSound's published copy is not
  affected** (`dotnet run --project src\CabSound.App` would use its own data folder next to the debug exe: check
  that first; if it would touch `App\` or Equalizer APO's files, skip this step and say so in the report).
- [ ] **Step 5: Commit** `feat: cabinet windows can be turned and remember their place`.

### Task 6: notes

**Files:**
- Modify: `HANDOFF.md`, `CLAUDE.md` (the `src/CabSound.App` line), `docs/superpowers/specs/2026-11-12-speaker-check-design.md`
  (one line at the top: "Step 2 was changed on 2026-11-12: see `2026-11-12-speaker-check-own-pace-design.md`.")

- [ ] **Step 1: HANDOFF.md**, new section at the top of "Speaker check": what changed for the owner, the test count,
  "built, NOT published", decided-while-building items, what is not unit-tested, the spec's two cabinet check
  lists, and the known limits (message boxes upright; mouse moves sideways on a turned window; drop-downs and
  tooltips in a turned window not seen; place in WPF units).
- [ ] **Step 2: Run** `dotnet test tests\CabSound.Core.Tests` once more and write the real count into both files.
- [ ] **Step 3: Commit** `docs: speaker check at the owner's pace, turning windows`.
