# Speaker check ("in-app voice check") — design (2026-11-12)

> Step 2 was changed on 2026-11-12 (named speaker, fixed order, the owner's pace): see
> `2026-11-12-speaker-check-own-pace-design.md`.

Owner's decisions in chat on 2026-11-12: build it; "ask and fix" (not "only play"); test sound = clacks + a
spoken word. Everything else below is Claude's proposal until the owner approves this document.

## Goal
- The owner can check, inside CabSound, that each of the six speakers plays where CabSound thinks it does:
  backbox left / right, front exciters left / right (near the player), rear exciters left / right (near the backbox).
- Why: the routing has changed under him several times (driver change, Windows update, jack swap setting, reboot),
  and until now only the Probe `voice` mode with Claude at the console could check it.
- "Ask and fix": the check does not tell where a sound should be. The owner says where he heard it; CabSound
  compares, explains the result in plain words, and offers the one fix it can do itself (the jack swap).

## Not in this spec
The troubleshooting screen ("what does this table send", guided flipper check, buzz finder), a software fix for
left / right crossed speakers, sub and shaker, operation with cabinet buttons, checking VPX's own settings.

## Anti-goals
- Never change the jack swap on a result that is not exactly "front and rear exchanged on both sides".
- Never leave the cabinet in check mode: every way out restores table levels and Windows volume.
- The sound must not give the answer away (same sound on every speaker, random order).

## Approaches
1. **Core state machine + one window, on the calibration mode (chosen).** Same pattern as the exciter limit
   check: steps and verdict are pure logic in Core (tests first), a small WPF window shows them, the sound plays
   through `NoisePlayer` while the engine is in calibration mode. Reuses the start checks, "a table started"
   handling and volume restore that already exist and are tested.
2. Probe mode with questions in the console. Rejected: the owner would still need a console; that is today.
3. Play-only buttons on the Sound tab. Rejected by the owner ("ask and fix").

## Where it lives
Sound tab, next to "Side and Rear jacks swapped": button **"Check the speakers…"**, and under it one status line:
"Speakers checked on <date>: all correct" / "Speakers checked on <date>: <summary>" / "Speakers not checked yet".

Refuses to start, with the reason, exactly like the calibration windows (`CalibrationSession.CannotStart`): a
table is running, sound card not found, Equalizer APO not Active, or a calibration window is open. Only one of
the three windows (wizard, limit check, speaker check) can be open at a time.

## Check mode
The window uses the engine's existing calibration mode (`BeginCalibration` … `EndCalibration(null, …)`):
- Trial levels = the saved calibration, shifted so its highest group is 0 (today −22 / 0 / 0). So the three
  groups play at their calibrated balance, as a table at 0 / 0 / 0 would.
- Low cuts: the calibration mode's two 90 Hz cuts. 250 Hz dip and jack swap as set.
- Windows volume belongs to the window's slider (starts at 10 %), restored on the way out.
- Level keys, volume keys and the menu do nothing; a table that starts closes the window with the existing message.
- Nothing is saved by leaving, except the result (below) when the check was finished.

## The test sound
- Three sharp clacks 150 ms apart (the click of `ClickTest`), 250 ms pause, then the spoken word **"here"**.
- Why both: on this cabinet a sharp clack is clearly front or rear by ear, a voice is not (its low part travels
  through the cabinet; cabinet tests 2026-11-11). The word makes the sound easy to notice.
- One speaker = one channel (0 L, 1 R, 4 RL, 5 RR, 6 SL, 7 SR), all others silent.
- Peak level −12 dBFS for clacks and word. It repeats with a 1.5 s gap until the owner answers.
- The word is made once per run with Windows speech (`System.Speech`, already referenced in Platform),
  mono, at the card's sample rate. If speech is not available the check runs with clacks only and logs it.

## Steps
1. **Prepare.** Text: stand at the playing position; Popper may stay open but quiet. The test sound plays on
   both backbox speakers together; the owner sets the volume slider so it is clear, then Next.
2. **Six speakers, one at a time, in a random order** (new order every run). The window shows the cabinet from
   above with six buttons and asks "Where do you hear it?":

   ```
        Backbox left      Backbox right
        Rear left         Rear right        (near the backbox)
        Front left        Front right       (near you)

        [ Play again ]    [ Not heard ]     Speaker 3 of 6          [ Cancel ]
   ```

   A click on a place, or "Not heard", stores the answer and moves on. "Play again" restarts the sound.
   Back returns to the previous speaker and clears its answer. Esc does not cancel (as in the other windows).
3. **Result.** One verdict (next section), the "played → heard" list, and buttons: the fix when one is offered,
   "Check again" (new run from step 2, volume kept), Close.

## Verdict (Core, pure)
Input: for each of the six speakers, the place heard or "not heard".
- **All correct:** every speaker heard at its own place.
- **Not heard:** at least one "not heard". Names them: "check its cable and the amp channel". Wins over the rest.
- **Front and rear exchanged:** both backbox speakers correct, and each of the four exciters heard at the other
  end on the same side. Offers **"Switch 'Side and Rear jacks swapped'"**.
- **Left and right crossed:** in one or more pairs (backbox / front / rear) the two speakers are heard exchanged
  and everything else is correct. Names the pair(s): "two plugs are exchanged on the amp or the sound card".
- **Something else:** any other pattern. Shows the list and says: run it again; if it comes out the same, show
  this list to Claude.

## The jack swap fix
- Pressing the fix sets an undo point, toggles `Sound.JacksSwapped` (the calibration-mode file is rewritten with
  it at once) and starts a new run from step 2.
- Not known to work today: changing the sound settings while the engine is in calibration mode. The builder
  starts with an engine test for it (the calibration file is rewritten with the new jack swap; leaving
  calibration mode writes the normal file with the new setting).
- If that run is "all correct": done, the setting stays.
- If not: the result offers **"Switch it back"** (restores the setting) next to "Check again".

## What is saved
- `CabSoundData.SpeakerCheckOn` (date) and `SpeakerCheckSummary` (the verdict's one-line text), set when a run
  reaches the Result step; shown on the Sound tab. A cancelled run saves nothing.
- `CabSound.log`: one line per finished run with the verdict and the six "played → heard" pairs; one line when
  the jack swap is switched or switched back.
- The start-up message after a driver or card change (`ChannelCheckAdvice`) now says: Sound tab → "Check the speakers…".

## Code outline (follows the exciter limit check)
- Core: `SpeakerCheck` (state machine: steps, order passed in, answers, Back, verdict), `SpeakerVerdict`
  (kind + texts), `SpeakerCheckSound` (clacks + word samples → interleaved floats on one or two channels),
  data fields, engine method to save the result. All with tests first.
- Platform: `SpokenWord` (text → mono float samples at a given rate; null when speech is unavailable).
- App: `SpeakerCheckWindow`, the button and status line in `SoundView`, `CalibrationSession` extended to play a
  given sample source with given trial levels (today it only plays `CalibrationPlay` noise).
- Not unit-tested, as for the other windows: the window, `SpokenWord`, the session wiring.

## Left to the builder
Window size and wording details; whether the order comes from `Random.Shared.Shuffle` in the App or a seed;
the clack/word timing if the cabinet check shows it is too fast; how `CalibrationSession` is generalised.

## Cabinet checks (owner)
1. The button refuses while a table runs.
2. Prepare: sound on both backbox speakers, the slider changes it.
3. A normal run ends "all correct"; the Sound tab shows the date.
4. With the jack swap ticked on purpose before starting: the result says front and rear are exchanged, the fix
   unticks it, the next run is all correct.
5. Cancel in the middle: Popper's volume and levels are as before.
