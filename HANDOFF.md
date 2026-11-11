# CabSound — handoff (2026-11-10)

Read `CLAUDE.md` and `PLAN.md` first. Specs/plans: `docs/superpowers/specs|plans/2026-11-10-step-{d,e}-*`.

## Where things stand
- Branch `step-e/screens` (cut from `step-d/tray-app`; neither merged to main yet). 257 tests pass.
- **CabSound is running on the cabinet** from `App\CabSound.exe` (publish with `publish-app.bat`, run it by full path).
  PinVol is closed; config.txt uses `CabSoundSSF.txt` (original in `App\backups\config.txt.20261110-072121.bak`).
- Step D cabinet checks OK: take-over, import, keys + pop-up, rotation, level bar, volume step 1/2/5, restart
  remembers levels, include-write retry.
- **Step E done, owner-checked 2026-11-10:** tray → Open CabSound (or double-click): Now Playing, Tables, Calibration.
  Final review: 2 Important fixed (undo only reverts the window gesture; window edits send one value).
  Deferred minors: window centers on the cursor's monitor; state rebuilt while hidden; editing System doesn't
  re-apply volume for a running table not yet saved; slider value text can flicker mid-drag; +6 → +3 needs +2 first;
  edits queued after Exit are dropped; running table not yet saved can't be a copy target.
- Next: step F (on-screen menu + display settings).

## Exciter levels (fixed 2026-11-10, confirmed on the cabinet)
- Channel mapping resolved: voice check SL SR = front, RL RR = rear; rear L/R wiring fixed by owner; VPX `Sound3D = 5`.
- "Backwards" exciter levels = auto headroom (boosting the loudest group lowered all others). Now FIXED headroom
  = max calibration + boost limit, so each group moves only itself. Owner confirmed it works.
- Offsets now -10 cut / +3 boost (`SsfBoostLimitDb`, default 3). `ButtonPresses` (Core) holds the gesture +
  repeat logic (hold 17/18 for rear was tried, then replaced by PinVol's keys, see below).
- Overall level ~7 dB lower than PinVol era: owner to re-balance on the amp knobs (exciter/shaker up). Backbox
  calibration can rise for free (not the loudest group). If still quiet with knobs maxed: boost limit 0.
- Rows still above +3 front: "System" (+6), "VP.Nightmare Before Christmas" (+10); owner lowers them with buttons.
- `OverlayMenu` (not used by the App yet) still clamps ±SsfLimitDb: give it cut/boost when step F starts.
- Controls = PinVol's keys now (keyboard hook): Ctrl(magna)+F4/F5 rear, Ctrl+F9/F8 global, Ctrl+Enter night. Owner: all working.
- Shaker felt weakly: likely the two 90 Hz low cuts on SL SR RL RR in config.txt (amp builds the shaker from
  the exciter inputs). Owner: tune later (crossover, step I / bass routing result in PLAN.md).

## Remaining cabinet checks (plan task 9)
- Loudness after amp-up (~5 dB), Back to PinVol (config.txt hash must match the backup), Start with Windows + reboot.
