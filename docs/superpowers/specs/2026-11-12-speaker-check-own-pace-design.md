# Speaker check at the owner's pace + cabinet windows that turn — short design (2026-11-12)

Two parts, built in this order: Part 1 the speaker check's step 2, Part 2 (at the end) the turning windows.

# Part 1: speaker check at the owner's pace

Changes step 2 of the speaker check (`2026-11-12-speaker-check-design.md`). Everything not named here stays.

## Why
Owner, after the 16:09 publish: "the blind check goes too fast. I want to do the check at my own pace, then let
know if it was right, wrong or not heard." Today the window does not say which speaker plays, and a click on an
answer moves straight to the next speaker.

## Goal
- The window names the speaker that is playing. It keeps playing until the owner moves on.
- The owner marks it Right place / Wrong place / Not heard and presses Next when he is ready.
- CabSound can still tell "front and rear exchanged" and offer the jack swap fix.

## Not in this change
A second (blind) mode, a free pick of any speaker, operation with cabinet buttons, the Prepare and Result steps,
the verdict rules, what is saved and logged.

## Anti-goals
- No confirmation dialogs.
- Never move to the next speaker by itself.
- The old anti-goal "the sound must not give the answer away" is dropped (owner's choice).

## Approaches
1. **Named, own pace, replaces the blind step (owner chose this).** One mode. Trade-off: knowing the name can
   make him hear what he expects (low sounds travel through the cabinet); the text says to judge by the clacks.
2. Keep it blind, only slow it down. Rejected: still a quiz, not what the owner described.
3. Both as two buttons. Rejected: two tools for one job.

## Step 2, new (owner approved the sketch and the four calls below in chat)

```
Step 2 of 3: Listen to each speaker                       Speaker 2 of 6

   Now playing:  BACKBOX RIGHT

   ( ) Right place    ( ) Wrong place    ( ) Not heard

   Where did you hear it?            <- only when "Wrong place" is marked
     Backbox left    (Backbox right)
     Rear left       Rear right        (near the backbox)
     Front left      Front right       (near you)

   [ Play again ]  [ Stop ]                    [ Back ]  [ Next ]  [ Cancel ]
```

- Order is fixed: backbox left, backbox right, front left, front right, rear left, rear right (`Speakers.All`).
  "Check again" uses the same order.
- Radio buttons. Next is grey until one is marked; with "Wrong place" also until a place is picked. The speaker's
  own place cannot be picked there.
- The sound repeats until Next, Back, Stop or Cancel. Stop = silence on this speaker; Play again restarts it.
- Slower sound: clacks 300 ms apart (was 150), 3 s gap before the repeat (was 1.5). Word and level unchanged.
- Exciter names carry their note: "(near you)" / "(near the backbox)".

## Claude's calls (not asked; say if wrong)
- Back shows the earlier speaker with its mark kept (today Back clears it); it can be changed, then Next.
- From the first speaker, Back goes to Prepare and the marks are kept until a new run starts.
- Next on the sixth speaker goes to the Result.
- Help text of the step: "Judge the place by the clacks; the word can be heard all over the cabinet."

## Code
- Core `SpeakerCheck` (tests first): no order from outside; per speaker an answer that is empty, right, not
  heard, or wrong with/without a place; `Next()` only moves when the answer is complete; `Back()` keeps answers.
  Right = heard at its own place, so `SpeakerVerdict.From` and its tests stay as they are.
- Core `SpeakerCheckSound`: the two timing constants; its tests follow.
- App `SpeakerCheckWindow`: the layout above, Stop, no shuffle. Not unit-tested, as before.
- Docs: comments that say "random order" / "never gives the answer away"; HANDOFF cabinet checks.

## Cabinet checks (owner; replace checks 3 and 4 of the first spec)
1. Each speaker is named and plays until Next; nothing moves by itself; the pace feels right.
2. Six times "Right place" ends "All correct".
3. Jack swap ticked first: mark the four exciters "Wrong place" with the place heard → "Front and rear exchanged",
   the fix unticks it, the next run is all correct.
4. Back shows the earlier mark; Stop silences; Play again restarts.

---

# Part 2: the three cabinet windows can be turned

## Why
Owner 2026-11-12: "make the desktop window rotatable so I can reposition it when standing at the front of the
cab." The playfield screen is turned, so a normal window on it reads sideways from the playing position.

## Goal
- The speaker check, the calibration wizard and the exciter limit check (owner chose these three) can be turned
  in steps of 90° and dragged to where the owner wants them. Rotation and place are remembered.

## Not in this part
The main CabSound window and its tabs, the amp guide window, Windows' own message boxes (they stay upright),
turning the mouse pointer's movement, operation with cabinet buttons.

## Approaches
1. **One shared frame for the three windows (chosen).** The window has no Windows title bar; CabSound draws its
   own bar (title, Rotate, X) and turns bar + content together, as the on-screen menu already does
   (`LayoutTransform`). One piece of code, the three windows only say what their content is.
2. Turn only the content and keep Windows' title bar. Rejected: the bar and the X stay sideways, and the window's
   shape would not follow the content.
3. Use the Display tab's menu rotation, no button. Rejected: the owner also uses these windows on the desktop
   screen, where the menu's rotation is wrong.

## Behaviour
- Own bar at the top of the (turned) content: the window's title, **Rotate** (90° clockwise per press), **X**.
  Drag the bar to move the window, also to another screen.
- X does what Cancel / Close does today. Esc still does not close.
- The window's outline follows the turn (640 wide upright = 640 high when turned 90°).
- One shared setting for the three windows: rotation + place. First time: upright, centre of the main screen (as
  today). Saved when the window closes.
- If the saved place is no longer on any screen (screen unplugged), the window opens in the centre of the main
  screen with the saved rotation.

## Claude's calls (say if wrong)
- One setting for all three windows, not one each.
- Starts upright the first time (does not copy the menu's rotation).
- A thin border around the window, since Windows' frame is gone.
- No resize handle (none today either: the height follows the content).

## Code
- Core (tests first): `ToolWindowPlace(Rotation, X, Y)` in the data file (null = never set); next rotation;
  "is this place on one of these screens, else the centre of the main one"; outline size for a rotation; engine
  method to save it.
- App: `ToolWindowFrame` (borderless window setup, the bar, turning, dragging, saving on close) used by
  `SpeakerCheckWindow`, `CalibrationWizardWindow`, `ExciterLimitWindow`. Not unit-tested, like the windows.
- Known limits to write in HANDOFF: message boxes upright; the mouse moves sideways on a turned window; a drop-down
  list or tooltip inside a turned window must be looked at on the cabinet.

## Cabinet checks (owner)
1. Each of the three windows: Rotate turns it 90° per press, everything inside still works (buttons, sliders,
   typing a reading in the wizard).
2. Drag it by its bar to the playfield screen; close; open again: same place, same rotation. Open one of the
   other two: same place and rotation.
3. X = Cancel: table sound and volume are as before.
4. Text is readable from the playing position; say if it should be bigger.
