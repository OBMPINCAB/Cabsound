# Speaker Check Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A "Check the speakers…" window on the Sound tab: the same test sound on one speaker at a time, the owner says where he heard it, CabSound gives a verdict and can switch the jack swap.

**Architecture:** Same shape as the exciter limit check. Pure logic in Core (`SpeakerCheck` state machine, `SpeakerVerdict`, `SpeakerCheckSound`), one WPF window in App, sound through `NoisePlayer` while the engine is in its existing calibration mode. Platform only makes the spoken word.

**Tech Stack:** .NET 10, xUnit (`tests\CabSound.Core.Tests`), WPF, NAudio, `System.Speech` (already referenced in `CabSound.Platform.csproj`, uncommitted: commit it with Task 5).

**Spec:** `docs/superpowers/specs/2026-11-12-speaker-check-design.md`

## Global Constraints
- TDD in Core: test first, see it fail, then code. Run `dotnet test tests\CabSound.Core.Tests`.
- The engine thread is the only writer of the engine (`Workers.Run`); windows never touch it directly.
- Channels (7.1 order): backbox L R = 0 1, front exciters RL RR = 4 5, rear exciters SL SR = 6 7.
- Clacks and word peak at −12 dBFS; three clacks 150 ms apart; 250 ms pause; word; 1.5 s gap; repeat.
- The jack swap is switched only on the exact "front and rear exchanged" verdict.
- Esc never cancels the window. Texts in plain words, no jargon.
- App and Probe must build with 0 warnings.

## Review Focus
1. Two speakers answered with the same place (a slip of the mouse): verdict "something else", no crash, no fix offered. (Task 2)
2. "Not heard" on one speaker while the other exciters look exchanged: "not heard" wins, no jack swap fix. (Task 2)
3. Exciters exchanged front/rear but the backbox is crossed too: "something else", no jack swap fix. (Task 2)
4. Windows speech not available: the sound is clacks only and still repeats. (Task 1)
5. Jack swap switched while the check is open: the check file gets it at once, and the normal file has it after closing. (Task 4)

---

### Task 1: The test sound (Core)

**Files:** Create `src/CabSound.Core/SpeakerCheckSound.cs`, `tests/CabSound.Core.Tests/SpeakerCheckSoundTests.cs`

**Interfaces — Produces:**
```csharp
public sealed class SpeakerCheckSound(int sampleRate, int channels, int[] playOn, float[]? word)
{
    public const double LevelDb = -12;
    public int Read(float[] buffer, int offset, int count);   // interleaved floats, like ClickTest
}
```
Clack = `ClickTest`'s burst (20 ms noise, `exp(-t*500)`), at 0, 0.15, 0.30 s. Word starts at 0.57 s, scaled so its
own peak is −12 dBFS (a silent or empty word counts as no word). Period = end of word (or 0.32 s) + 1.5 s.
`channels < 8` throws `ArgumentException`, as `ClickTest` does.

- [ ] Tests (48000 Hz, 8 ch, `playOn` = [4], word = 4800 samples of 0.5f):
  - `OnlyTheChosenChannelsSound`: read 3 s; every sample on channels other than 4 is 0; channel 4 is not all 0.
  - `PeakIsMinus12Dbfs`: max |sample| ≤ 0.2512 and ≥ 0.2 (both clack part and word part, checked separately by time).
  - `ThreeClacksThenSilenceThenWord`: channel 4 non-zero inside [0, 0.02], [0.15, 0.17], [0.30, 0.32] s; all 0 in [0.33, 0.56] s; non-zero in [0.57, 0.67] s.
  - `RepeatsAfterTheGap`: all 0 in [0.68, 2.16] s; non-zero again in [2.17, 2.19] s.
  - `WithoutAWord_ClacksOnlyAndRepeats`: word null; non-zero in [1.82, 1.84] s.
  - `TwoChannels_BothSound`: `playOn` = [0, 1]; both non-zero in [0, 0.02] s.
  - `NeedsEightChannels`: channels 2 → `ArgumentException`.
- [ ] Run: fails to compile. Implement. Run: all pass. Commit `feat: speaker check sound (clacks + word)`.

### Task 2: Speakers and verdict (Core)

**Files:** Create `src/CabSound.Core/Speakers.cs`, `src/CabSound.Core/SpeakerVerdict.cs`, `tests/CabSound.Core.Tests/SpeakerVerdictTests.cs`

**Interfaces — Produces:**
```csharp
public enum Speaker { BackboxLeft, BackboxRight, FrontLeft, FrontRight, RearLeft, RearRight }
public static class Speakers
{
    public static IReadOnlyList<Speaker> All { get; }       // the six, in enum order
    public static int Channel(Speaker s);                   // 0 1 4 5 6 7
    public static string Name(Speaker s);                   // "Backbox left", "Front right", "Rear left" …
}
public enum VerdictKind { AllCorrect, NotHeard, FrontRearExchanged, LeftRightCrossed, Other }
public sealed record SpeakerVerdict(VerdictKind Kind, string Summary, string Advice, IReadOnlyList<string> Lines)
{
    public static SpeakerVerdict From(IReadOnlyDictionary<Speaker, Speaker?> heard);   // null = not heard
}
```
Rules, first match wins: any null → `NotHeard`; all own place → `AllCorrect`; backbox correct and each exciter
heard at the other end, same side → `FrontRearExchanged`; every pair (backbox / front / rear) either correct or
exactly exchanged, at least one exchanged → `LeftRightCrossed`; else `Other`. `heard` missing a speaker →
`ArgumentException`.

Texts (exact):
- Summary: `all correct` · `not heard: Front left, Rear right` · `front and rear exciters are exchanged` ·
  `left and right are crossed: front exciters` (pairs named `backbox`, `front exciters`, `rear exciters`, comma-separated) ·
  `speakers are not where expected`.
- Advice: AllCorrect `Every speaker plays where it should.` · NotHeard `Check the cable and the amp channel of each speaker listed as not heard.` ·
  FrontRearExchanged `The Side and Rear jacks are the other way round. CabSound can switch its jack swap setting for you.` ·
  LeftRightCrossed `Two plugs are exchanged on the amp or the sound card for each pair named.` ·
  Other `Run the check again. If it comes out the same, show this list to Claude.`
- Lines, one per speaker in enum order: `Front left: correct` / `Front left: heard at Rear left` / `Front left: not heard`.

- [ ] Tests: `Channel` and `Name` for all six; one test per rule above; Review Focus 1 (FrontLeft and FrontRight
  both answered FrontLeft → `Other`), 2 (exchange pattern with RearRight null → `NotHeard`, summary names only
  Rear right), 3 (exciters exchanged + backbox crossed → `Other`); `LeftRightCrossed` with two pairs names both;
  `Lines` has six entries in enum order; missing speaker throws.
- [ ] Red, implement, green. Commit `feat: speaker verdict`.

### Task 3: The steps (Core)

**Files:** Create `src/CabSound.Core/SpeakerCheck.cs`, `tests/CabSound.Core.Tests/SpeakerCheckTests.cs`

**Interfaces — Consumes:** Task 2. **Produces:**
```csharp
public enum SpeakerStep { Prepare, Listen, Result }
public sealed class SpeakerCheck(GroupLevels calibration, IReadOnlyList<Speaker> order)
{
    public SpeakerStep Step { get; }
    public int Number { get; }                 // 1..6 while listening
    public Speaker Current { get; }            // the speaker playing while listening
    public GroupLevels Trial { get; }          // calibration shifted so its highest of Backglass/Rear/Front is 0, Sub 0
    public int[]? PlayingOn { get; }           // Prepare [0,1]; Listen [channel of Current]; Result null
    public SpeakerVerdict? Verdict { get; }    // non-null on Result only
    public void Next();                        // Prepare → Listen (speaker 1)
    public void Heard(Speaker? place);         // Listen: stores, next speaker; after the sixth → Result
    public void Back();                        // Listen: previous speaker, its answer cleared; at speaker 1 → Prepare
    public void Again(IReadOnlyList<Speaker> order);   // Result → Listen speaker 1, answers cleared, new order
}
```
`order` (constructor and `Again`) must hold each of the six exactly once, else `ArgumentException`. Methods do
nothing in steps they don't belong to.

- [ ] Tests: starts at Prepare playing [0,1]; `Trial` for calibration (−12, 10, 10, 0) is (−22, 0, 0, 0); Next →
  Listen, `Number` 1, `Current` = order[0], `PlayingOn` = its channel; six `Heard` → Result with a verdict built
  from the answers (answer everything correct → AllCorrect); Back at speaker 3 → speaker 2 and a new answer
  replaces the old one in the verdict; Back at speaker 1 → Prepare; `Heard` in Prepare and in Result does nothing;
  `Again` → Listen 1 with the new order, old answers gone; bad order (5 entries, duplicate) throws.
- [ ] Red, implement, green. Commit `feat: speaker check steps`.

### Task 4: Engine and data

**Files:** Modify `src/CabSound.Core/CabSoundDataFile.cs`, `CabSoundEngine.cs`, `EngineState.cs`, `ChannelCheckAdvice.cs`;
tests `CabSoundEngineCalibrationTests.cs`, `CabSoundDataFileTests.cs`, `ChannelCheckAdviceTests.cs`

**Interfaces — Produces:**
```csharp
public sealed record SpeakerCheckResult(string Summary, string CheckedOn);          // CabSoundDataFile.cs, next to ExciterLimit
// CabSoundData: new last parameter  SpeakerCheckResult? SpeakerCheck = null
// EngineState:  new last parameter  SpeakerCheckResult? SpeakerCheck = null
public void SaveSpeakerCheck(string summary, DateOnly today, long nowMs);             // CabSoundEngine, like SaveExciterLimit
```

- [ ] Tests:
  - `SetSound_WhileCalibrating_RewritesTheCheckFileWithTheJackSwap`: begin calibration, `SetSound(sound with { JacksSwapped = true }, 0)`, `Tick` past the write delay → last include equals `EqApoFile.BuildCalibration(...)` for the trial with the new sound.
  - `EndCalibration_AfterSetSound_NormalFileHasTheJackSwap`: then `EndCalibration(null, …)` → last include contains `Copy: SL=RL SR=RR RL=SL RR=SR`; saved data has `JacksSwapped` true.
  - `SaveSpeakerCheck_StoresSummaryAndDate` and `State` shows it; data file round-trips `SpeakerCheck`; an old file without it loads as null.
  - `ChannelCheckAdvice`: text contains `Check the speakers` and no longer `Probe`.
- [ ] Red. Implement; if the first test shows the file is not rewritten in calibration mode, make `SetSound` write the include at once while `Calibrating`. New advice ending: `…may have moved. Open the Sound tab and press "Check the speakers…": it tells you if the jack swap must change.` Green. Commit `feat: speaker check result in data and engine`.

### Task 5: Spoken word (Platform) and session playback (App)

**Files:** Create `src/CabSound.Platform/SpokenWord.cs`; modify `src/CabSound.App/CalibrationSession.cs`; commit `src/CabSound.Platform/CabSound.Platform.csproj` (the `System.Speech` line).

**Interfaces — Produces:**
```csharp
public static class SpokenWord { public static float[]? Render(string text, int sampleRate); }   // mono floats; null = no speech
// CalibrationSession:
public void PlaySamples(GroupLevels trial, Func<int, int, Func<float[], int, int, int>>? source);  // null = silence
public void SaveSpeakerCheck(string summary);
public void SetJackSwap(bool on);      // undo point + SetSound on the engine thread
```
`Render`: `SpeechSynthesizer` to a memory stream as 16-bit mono PCM at `sampleRate`; any exception → log nothing,
return null. `PlaySamples`: stop, send `SetCalibrationTrial(trial, null)`, play the source (always restarts; clears
`_playing`); a start problem ends the session like `Play` does.

- [ ] Implement (no unit tests: Windows-only, as for `NoisePlayer`). Build App: 0 warnings. Commit `feat: spoken word and sample playback for the speaker check`.

### Task 6: Window and Sound tab (App)

**Files:** Create `src/CabSound.App/SpeakerCheckWindow.cs`; modify `src/CabSound.App/SoundView.cs`

**Consumes:** Tasks 1–5; `VolumeRow`, `CalibrationSession.CannotStart/Start/OnState/Stopped`, pattern of `ExciterLimitWindow` and `CalibrationView.StartSession`.

- [ ] `SpeakerCheckWindow(CalibrationSession session, EngineState state)`: title "CabSound: check the speakers", width 640.
  - The word: `SpokenWord.Render("here", rate)` inside the `PlaySamples` callback (it gets the card's rate), on first use, then kept for the window's life. Log once when it is null ("Speaker check: no Windows voice, clacks only").
  - Order: `Random.Shared.Shuffle` of `Speakers.All` per run.
  - Prepare: text from the spec, `VolumeRow`, Next. Listen: "Where do you hear it?", 3 × 2 grid of place buttons in the spec's layout with the "(near the backbox)" / "(near you)" notes, "Play again", "Not heard", Back, "Speaker n of 6". Result: verdict summary (first letter capitalised), advice, the six lines, and buttons: "Switch 'Side and Rear jacks swapped'" (only `FrontRearExchanged`), "Switch it back" (only when this window switched it and the latest verdict is not `AllCorrect`), "Check again", Close. Cancel always; not `IsCancel`.
  - Every `Refresh` plays `check.PlayingOn` through `session.PlaySamples(check.Trial, …SpeakerCheckSound…)`, or null on Result. Play only when step or speaker changed, or on "Play again".
  - On reaching Result: `Log.Write("Speaker check: <summary>; <six lines joined by ' | '>")` and `session.SaveSpeakerCheck(summary)`.
  - The fix: `session.SetJackSwap(!state.Sound.JacksSwapped)` (track the current value in the window), log "Speaker check: jack swap switched on/off", then `check.Again(new order)`. "Switch it back" does the reverse and logs "…switched back", then stays on the Result.
  - `OnClosed` / `Stopped` handling exactly as `ExciterLimitWindow`.
- [ ] `SoundView`: button "Check the speakers…" under the jack swap box; status line `Speakers checked on <date>: <summary>` or `Speakers not checked yet`; `StartSession`/`EndSession` as in `CalibrationView`; `ShowState` forwards to `_session?.OnState(s)`. Replace the two "run the Probe voice check" texts with: "After changing the jack swap or the sound card, press Check the speakers…".
- [ ] Build App and Probe: 0 warnings. Run all tests. Commit `feat: speaker check window`.

### Task 7: Docs
- [ ] `HANDOFF.md` (what was built, cabinet checks from the spec, what is not unit-tested), `CLAUDE.md` (test count, layout line, "next"), `PLAN.md` Decisions. Commit `docs: speaker check built`.

## Cabinet checks (owner)
The five in the spec, plus: a table started while the window is open closes it with the message and saves nothing.
