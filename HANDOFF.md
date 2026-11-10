# CabSound — handoff (2026-11-10)

Read `CLAUDE.md` and `PLAN.md` first. Step D spec/plan: `docs/superpowers/specs|plans/2026-11-10-step-d-*`.
Ledger with every ruling: `.superpowers/sdd/2026-11-10-step-d-tray-app/progress.md` (git-ignored).

## Where things stand
- Branch `step-d/tray-app` (not merged). 179 tests pass. Tasks 1–8 done, final review done (2 Important fixed).
- **CabSound is running on the cabinet** from `App\CabSound.exe` (publish with `publish-app.bat`, run it by full path).
  PinVol is closed; config.txt uses `CabSoundSSF.txt` (original in `App\backups\config.txt.20261110-072121.bak`).
- Cabinet check (task 9) done so far: take-over OK, import OK, buttons + pop-up OK, rotation fixed, level bar
  + volume step 1/2/5 added (owner request), restart remembers levels, include-write retry added.

## PAUSED: exciter channel mapping
- Owner's report: front exciter buttons seemed to change the rear exciters; flipper sounds in odd places.
- Tone/chime tests by ear were contradictory (tones ring through the whole playfield). See ledger.
- Resolved: voice check confirmed SL SR = front, RL RR = rear; rear L/R wiring fixed by owner; 830b566 remap undone.
  CLAUDE.md "Cabinet facts" and PLAN.md were updated with that first run's mapping — re-check them too.
- Next: run `tools\CabSound.Probe\bin\Release\net10.0-windows\CabSound.Probe.exe clicks 900 -20`
  (ch4 RL = 1 click, ch5 RR = 2, ch6 SL = 3, ch7 SR = 4, repeating every 4 s). Owner names the loudest
  count at each corner (front = lockdown bar end). Then decide: wiring fix vs. button mapping.
- Owner said not to rewire until the mapping is confirmed.

## While owner was away (2026-11-10)
- Deferred review fixes committed (3dc6da4), build-verified only; running App\CabSound.exe NOT updated yet (republish when back).
- Step E DRAFT for review: docs/superpowers/specs/2026-11-10-step-e-screens-DRAFT.md (5 open questions).

## Remaining cabinet checks (plan task 9)
- Loudness after amp-up (~5 dB), Back to PinVol (config.txt hash must match the backup), Start with Windows + reboot.
