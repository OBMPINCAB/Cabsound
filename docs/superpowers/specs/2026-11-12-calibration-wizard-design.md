# Calibration wizard + exciter limit check — design (2026-11-12)

Approved by the owner in chat on 2026-11-12 (goal, amp knobs, operation, method, design sections 1–3,
exciter limit check added on request).

## Goal
- **Calibrated = equal loudness:** backbox, front exciters and rear exciters each read the same on a phone
  sound-level meter at the playing position. Presets then set the taste on top of a neutral base.
- The amp knobs do the coarse work, software only the small rest (less software cut = less noise; today the
  backbox is cut about 22 dB in software).
- Robust: repeated readings, a spread check, a verify round, and nothing saved until the owner applies.
- Second, optional tool: find how low the exciter low cut can go before the exciters rattle.

## Decisions (owner)
- Meter: Android phone app; readings are typed in. Operated with keyboard and mouse in a CabSound window.
- Method: hybrid. Phase 1 = amp knobs, live. Phase 2 = typed readings, computed fine trim, verify.
- The wizard changes only the three calibration numbers. Presets and table adjustments are never touched.
- Exciter limit check: own button, by ear and feel, changes only the "(listen for rattle)" warning.

## Not in this spec
Per-speaker (left / right) correction (this spec only measures and reports the difference; a correction needs
levels per speaker in `CabSound.txt` and the data, and is decided after the first readings), measuring sub and shaker, operation with cabinet buttons, the in-app voice
check, the troubleshooting screen (own specs), restoring an earlier calibration from stored readings.

## Where it lives
Calibration tab, two new buttons above the sliders (the sliders stay for hand changes):
- **"Calibrate with a phone meter…"** opens the wizard window.
- **"Find the exciter limit…"** opens the limit check window.
- Under them: "Calibrated with a phone meter on <date>" and "Lowest clean exciter cut: <label> (<date>)", or
  "Not calibrated with a meter yet" / "Exciter limit not measured yet".

Both windows refuse to start, with the reason, when:
- a table is running (anything other than System or PinUP Popper);
- the sound card is not found;
- Equalizer APO's status is not Active (`EqApoCheck.Status`; catches "audio enhancements off").

Only one of the two windows can be open at a time.

## Calibration mode (both windows)
While a window is open the engine is in calibration mode:
- `CabSound.txt` is written from trial values only: all three groups at `trial − boost limit`
  (boost limit = 6, so −6 dB when the trial is 0 / 0 / 0). Presets and table adjustments are ignored.
- Low cuts: two 90 Hz cuts on every group (level wizard); the limit check sets the exciter cut per step.
  The 250 Hz dip and the jack swap stay as set.
- Level keys, volume keys and the on-screen menu do nothing.
- Windows volume belongs to the window's own slider: starts at 10 %, range 0–100.
- Leaving calibration mode (Apply, Cancel, window closed, CabSound exit, a table starts, playback error):
  noise stops, the normal `CabSound.txt` is written again, Windows volume is set for the current table again.
  After a crash the next start does the same anyway.

## The noise
- **Level noise:** pink noise limited to 500 Hz–2 kHz, −20 dBFS RMS. Above every low cut and the 250 Hz dip,
  away from sub, shaker and rattles, and where a phone microphone is trustworthy.
- **Low noise (limit check):** pink noise limited to 30–200 Hz, −20 dBFS RMS.
- The two channels of a pair get independent noise (identical noise on two speakers makes the reading
  change with small phone movements).
- Every start fades in over 0.5 s. One group plays at a time.
- Channels as today (`TestTone.ChannelsFor`): backbox = L R, front exciters = RL RR, rear exciters = SL SR.

## Wizard steps
Every step has Back, Next and Cancel. Next is enabled once the step's reading is valid.

1. **Prepare.** Text: meter app on A-weighting and Slow; stand at the playing position; phone at head height
   pointing at the playfield, same spot for every reading; room quiet; close or mute Popper.
   Input: the room reading, nothing playing.
2. **Loudness (front exciters = reference).** Trial 0 / 0 / 0. Level noise on the front exciters; the owner
   raises the wizard's volume slider until the meter shows about 75 dB. Input: the reading.
   Valid: 65–85 dB and at least 10 dB above the room; otherwise the hint says louder / quieter.
3. **Backbox knob.** Level noise on the backbox. Text: turn **Speaker** on the amp until the meter shows about
   <reference>. Input: the reading reached.
4. **Rear exciter knob.** Same with **Back volume**, noise on the rear exciters.
   - Steps 3 and 4: within 3 dB of the reference = "good". 3–10 dB off = accepted, "software does the rest".
     More than 10 dB off = the wizard suggests turning **Front volume** the other way and going back to step 2;
     the owner may still continue.
5. **Fine trim.** Three rounds of front, backbox, rear (9 readings). Each group plays until its reading is
   typed and Enter is pressed, then the next group starts.
   - Spread per group = highest − lowest reading. All spreads ≤ 2 dB = done.
   - Otherwise one extra round (12 readings in all). The spread is then taken over the three readings
     closest to the group's median. Still above 2 dB: message (phone moved, room noise), choice Retry step 5
     or Cancel.
6. **Check.** Shows old → new calibration. Plays each group once with the new numbers as trial. Input: three
   readings.
   - Pass: highest − lowest ≤ 2 dB.
   - Fail: one correction pass (below) and one more check. Second fail: choice "Keep the new values" or
     "Keep the old values".
7. **Left / right check (optional, "Skip" button).** Check only: nothing is corrected. Level noise on one
   speaker at a time, with the new numbers as trial: backbox left, backbox right, front-left exciter,
   front-right, rear-left, rear-right. Input: six readings (type, Enter, next speaker plays).
   - Shown per pair: `left − right`, one decimal. Under 2 dB: "even". 2 dB or more: "Front exciters: left
     2.5 dB louder than right", with the advice to check that exciter's mounting and wiring first and to tell
     Claude (a correction per speaker is not built yet).
   - A reading less than 10 dB above the room: hint that it is unreliable, raise the slider and repeat the pair.
   - The six readings and the three differences go to `CabSound.log`. Nothing else is saved.
8. **Done.** "Apply" saves. Text: "Set the overall loudness with **Master** on the amp. Presets and table
   adjustments were not changed. Sub and shaker are not measured: set them by feel on their knobs."
   Button "Find the exciter limit…" (applies first, then opens the limit check).

## Rules and numbers
- A reading: 30–110 dB, one decimal allowed, comma or point. Anything else: the box stays, with a hint.
- Group value in step 5 = median of its readings (of the three closest to the median when there are four).
- **New calibration:** quietest group (lowest median) = 0; every other group = `quietest − its median`,
  rounded to whole dB, so 0 or negative; never below −30.
- **Correction pass:** from the check readings, `new = new + round(lowest reading − its reading)` per group,
  then shifted so the highest is 0; never below −30.
- Headroom after applying = highest calibration (0) + boost limit = 6 dB.
- **Apply:** backup of `CabSound.json` to `App\backups`, settings undo point, the three calibration values and
  `CalibratedOn` saved. All readings, the wizard volume and the old and new values go to `CabSound.log`.
- Cancel at any step saves nothing.

## Exciter limit check
Run after the level wizard (level changes where rattle starts). By ear and feel, no meter.

1. **Prepare.** Text: turn **Shaker volume** down on the amp and note its position (the amp builds the shaker
   from the exciter inputs, so it would run hard and hide the exciters); this test is loud and low on purpose.
   The owner sets the window's volume slider to the loudest they ever play (level noise on the front
   exciters plays while they set it, with the current calibration as trial).
2. **Front exciters**, then 3. **Rear exciters.** Low noise on that pair, written at the highest level a
   preset + table can reach (`calibration + boost limit − headroom` = `calibration − highest calibration`,
   i.e. trial = that + 6; never written above 0 dB). The exciter cut steps from safe to open:
   150 Hz, 120 Hz, two 90 Hz cuts, 90 Hz, 60 Hz, 50 Hz, 40 Hz, Off. Each step fades in; buttons **Clean**,
   **Rattle**, **Play again**.
   - First Rattle ends the group: its limit = the step before. Rattle at 150 Hz: limit = 150 Hz, with a note
     that even the safest cut rattles at this loudness. Clean down to Off: limit = Off.
4. **Result.** Cabinet limit = the more protective of the front and rear limits (the exciter low cut is one
   setting for both pairs). Shown as "Lowest clean exciter cut: 60 Hz" with the front and rear results.
   Text: put **Shaker volume** back. "Save" stores the limit; Cancel stores nothing.

What the limit changes:
- Only the rattle warning. Today an exciter cut under 60 Hz is "risky" (fixed guess). With a saved limit, an
  exciter cut is risky when it is more open than the limit in the step order above. No limit saved = today's rule.
- No preset or table is changed. The existing one-time rattle warning and "(listen for rattle)" labels use
  the new rule.

## Data (CabSound.json)
- `CalibratedOn`: date of the last applied wizard run, or missing.
- `ExciterLimit`: `{ Cut, MeasuredOn }`, or missing. `Cut` as the cabinet low-cut choices: null = two 90 Hz
  cuts, 0 = off, else Hz.
- Changing a calibration slider by hand keeps `CalibratedOn`; the tab then shows "(changed by hand since)".
  For that, `CalibratedValues` (the three numbers the wizard applied) is saved with it.
- Old files without these fields load as "not calibrated" / "not measured".

## Code
Core (TDD):
- `BandNoise`: band-limited pink noise for a channel pair or a single channel, interleaved float samples like `TestTone.Read`;
  seeded; independent per channel; fade-in.
- `CalibrationMath`: reading parser, median, spread, new calibration, check verdict, correction pass,
  left / right difference and its verdict.
- `CalibrationWizard`: the steps as a state machine: current step, what plays (group, trial values), text
  values (reference, old → new), input validation, Back / Next / choices. No Windows code, no timers.
- `ExciterLimitCheck`: the limit check's steps as a state machine; the step order of the cuts; result.
- `LowCutChoices.IsRisky`: takes the saved limit; protective order of the cabinet choices in one place.
- `CabSoundEngine`: `BeginCalibration`, `SetCalibrationTrial(levels, exciterCut)`, `EndCalibration(apply)`,
  `SaveExciterLimit`; ignores level / volume / menu actions while in calibration mode; ends calibration
  mode when a table starts. `EqApoFile.Build` gets the trial state through its existing inputs.
- `EngineState`: calibration mode flag, `CalibratedOn`, `ExciterLimit` for the Calibration tab.

Platform:
- `NoisePlayer`: plays a sample source on the sound card (NAudio WASAPI shared, 8 channels). The Probe's
  tone-playing code (`ToneTest.Play`, `ToneProvider`, `ChannelMask`) moves here; the Probe uses it.

App:
- `CalibrationWizardWindow`, `ExciterLimitWindow`: thin; show the state machine's state, pass on clicks and
  typed readings, start / stop the `NoisePlayer`, call the engine through `Workers.Run` (engine thread stays
  the only writer).
- `CalibrationView`: the two buttons and the two status lines.

## When things go wrong
- Sound card lost or playback fails: the window stops, calibration mode ends, a message says why.
- A table starts while a window is open: the window closes, calibration mode ends, a message says so; the
  table gets its normal levels.
- CabSound exits with a window open: calibration mode ends first.
- Writing `CabSound.txt` fails: as today (retry and warning); the window shows the warning and stops.

## Tests
- Core unit tests:
  - `BandNoise`: RMS level, only the target channels play, the two channels differ, fade-in, energy inside
    the band and little outside it, same seed = same samples.
  - `CalibrationMath`: parser (decimal comma, range), median of 3 and of 4, spread, new calibration
    (quietest = 0, rounding, −30 floor), check pass / fail at exactly 2 dB, correction pass, left / right
    difference at exactly 2 dB.
  - `CalibrationWizard`: every step's validation, Back, extra round, retry, second check fail choices,
    left / right step skipped and done, nothing to apply after Cancel.
  - `ExciterLimitCheck`: rattle at the first step, in the middle, never; cabinet limit = more protective.
  - `LowCutChoices.IsRisky`: with and without a limit, every choice.
  - Engine: file content in calibration mode, keys ignored, ends on table start, Apply saves values + date +
    undo point, Cancel restores, hand change marks "changed by hand since".
- Not unit-tested: the two windows and `NoisePlayer`.

## Cabinet checks (owner)
1. Both buttons refuse to start while a table runs and when audio enhancements are off.
2. Wizard step 2: noise only from the front exciters, starts quiet, the slider makes it louder.
3. Steps 3 and 4: noise only from the backbox / only from the rear exciters; the amp knobs change the reading.
4. Step 5: nine readings go smoothly (type, Enter, next group plays); a deliberately wrong reading asks for
   an extra round.
5. Step 7: each of the six speakers plays alone, in the place its name says; the differences are shown; Skip works.
   Step 6 passes; Apply; the Calibration tab shows the new numbers and the date; Undo brings the old ones back.
6. Cancel in the middle: table sound and volume are as before.
7. A table sounds balanced afterwards; overall loudness set with Master.
8. Limit check: low noise on front then rear exciters, each step audibly lower; Rattle ends the group; the
   result is shown on the Calibration tab and the "(listen for rattle)" label follows it.
