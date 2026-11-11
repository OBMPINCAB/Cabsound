# CabSound — handoff (2026-11-11)

Read `CLAUDE.md` and `PLAN.md` first. Specs/plans: `docs/superpowers/specs|plans/`.

## Where things stand (2026-11-11, afternoon)
- **CabSound owns config.txt** (took over 2026-11-11 07:22; `config.txt` = one Include of `CabSound.txt`). It ran
  07:22–08:22, then Windows shut down. Not running now.
- **New sound-card driver, 2026-11-11 08:22:** C-Media `USBMULCD` 10.0.8.2167 (2016) replaced Microsoft's `usbaudio.sys`.
  The card is now "Speakers (USB Multi-Channel Audio Device)" with a new endpoint ID (`{7601e67a-...}`); the old
  "USB Sound Device" output shows as unplugged. Equalizer APO is registered on the new output (Probe `eqapo`: Active).
  Driver panel (`Cm106eye.exe`, tray): 8 CH in, 7.1 Speakers, 48 kHz, DSP effects off. Keep "7.1 Virtual Speaker
  Shifter" and "Xear Surround Max" off.
- **Built for it (commit d48155e, published to `App` 2026-11-11, 385 tests; not started on the cabinet yet):**
  - Saved card not found by ID or name → start-up asks the owner to pick the output (`SoundCardDialog`); the pick is
    saved as ID + card name without Windows' port number (`SoundCardChoice.NameHint`).
  - Start-up remembers the card's driver (`CabSoundData.DeviceDriver`, read via WMI in `AudioDevice.Driver`) and shows
    a "run the voice check" message when the driver or the card changed (`ChannelCheckAdvice`).
  - Probe `device [name]` / `eqapo [name]` (default name "USB"); `device` also prints the driver.
- **Sound-tab card picker (commits 58425f8 + d7b3c82, published to `App` 2026-11-11 10:03, 388 tests):** "Sound card" list on the Sound tab
  (`SoundView`), `CabSoundEngine.SetSoundCard` → `IEngineOutput.UseSoundCard`; switches the output at once, re-applies
  the table volume, saves, and forgets the old card's driver.
- **Saved card is wrong right now:** at 08:45 the owner picked "Digital Output (USB Multi-Channel Audio Device)" in
  the start-up dialog (S/PDIF, no Equalizer APO). The dialog text now says to pick "Speakers" (d7b3c82).
- **Owner checks for this:**
  1. Start `App\CabSound.exe`, Sound tab → Sound card: pick "Speakers (USB Multi-Channel Audio Device)".
     Table volume changes again; the Equalizer APO warning goes away.
  2. DONE 2026-11-11: Probe `voice` check with the jack swap ON (`Copy: SL=RL SR=RR RL=SL RR=SR`): owner heard all
     six channels in the right place. The swap stays ON with the C-Media driver. (The spoken clips are not in the
     project; they were made with Windows speech, 16-bit mono 48 kHz, in a temporary folder.)
  3. Restart CabSound: no dialog, no message.
- Known limits: the driver-change message is a plain message box (may open behind Popper at boot); a card change on
  the Sound tab has no Undo; Windows Update may replace the 2016 driver again.
- Old exe and CabSound.json from before these publishes are in `App\backups` (`*.20261111-084414.bak`,
  `*.20261111-085736.bak`). CabSound was force-closed for the 10:03 publish (it ignored a normal close request).
- Branch `step-f/menu` now also holds **"CabSound owns its Equalizer APO files"** (spec + plan of 2026-11-11, 371 tests, whole-branch review done):
  - `config.txt` becomes one Include line; CabSound writes `CabSound.txt` (low cuts + 250 Hz dip → levels → jack swap).
  - Start-up shows a **take-over preview** (carried over / dropped / not understood); Cancel changes nothing.
    The old config.txt is backed up to `App\backups`.
  - Cabinet settings on the new **Sound** tab: low cut Original (2× 90 Hz) / Gentle (backbox 40, exciters 60 Hz),
    250 Hz dip, "Side and Rear jacks swapped".
  - Per table: Backbox low cut and Exciter low cut (Cabinet default / Off / 40 / 60 / 90 / 120 Hz) in Now Playing,
    Tables and two new on-screen menu rows.
  - **"Back to PinVol" is removed** (owner: goes back by hand = copy the backup over config.txt, start PinVol).
  - Held level keys now change the sound while held (include written ~every 300 ms).
- Review findings of 2026-11-11 still open: failed volume set not retried (EngineOutput), volume keys swallowed when
  the card isn't found, PinVol killed without saving when it has no window, table detection polls WMI every 2 s,
  night mode not saved, hard-coded Equalizer APO / PinVol paths, orphaned doc comment in CabSoundApp.
- Flipper sounds spread over front and rear exciters: not solved, parked (owner may try VPX 10.8.1 later).

## Cabinet checks for "CabSound owns its files" (owner, nothing confirmed yet)
Publish with `publish-app.bat`, then start `App\CabSound.exe`.
1. It asks to close PinVol, then shows the preview: Original low cut, 250 Hz dip and jack swap carried over;
   `Preamp: -2 dB`, the SUB block and PinVol's Include dropped; nothing "not understood". Take over.
2. `config.txt` is two lines; `CabSound.txt` exists; the old config.txt is in `App\backups`.
3. Same sound as before on two or three tables. Overall level differs from PinVol (fixed headroom): re-balance on the amp.
4. Probe `voice` check: each channel in the right place with "jacks swapped" on.
5. Low cut per table (window and Magna + Vol Up menu) changes the sound and is remembered after a restart.
   Listen for a click when a level changes (filters are rewritten with the levels); if it clicks, tell Claude.
6. Sound tab → Gentle: more sub/shaker; listen for exciter rattle.
7. The on-screen menu now has 10 rows on the main page: check it still fits its box.
9. Pop-up shows a small line "Magna + Vol Up: full menu" (Display tab checkbox switches it off; kept after restart).
   The pop-up scales its content to its box, so check the level text is still big enough; the menu footer now reads
   "Start or Vol Up: close".
8. Menu auto-scroll: **FIXED, owner confirmed 2026-11-11.** Cabinet key log (12:02:23): with both flippers (Shift keys)
   pressed, Windows sent no key-up for either, and the menu's timer repeat ran for 13 s. `MenuSession` now repeats only
   on Windows' own key repeat (max one step per 100 ms), no timer (388 tests). Published to `App` 2026-11-11.
   Known limit: after a lost key-up, if the menu closes by its idle timeout, the first press of that flipper in the
   game may be swallowed once (`MenuHoldBack` keeps down/up paired; not changed, a held Start must not leak into VPX).
10. **Owner 2026-11-11: with the menu open in Popper, Popper scrolls its tables too** (PinOne's joystick buttons can't
   be held back). **Decided by the owner 2026-11-11: keep the menu in Popper as it is** (Popper scrolls, Start may
   launch the selected table). Step F item 7 is closed; no code change.
- Next after the checks: phone-meter calibration wizard, then profiles/presets (PLAN.md "Decisions").

## Older notes (2026-11-10; "config.txt uses CabSoundSSF.txt" and "Back to PinVol" below are history)

## Where things stand
- Steps D and E merged to `main`. 257 tests on `main`. **Step F is on branch `step-f/menu`** (320 tests): code done + reviewed, awaiting cabinet checks.
- **CabSound is running on the cabinet** from `App\CabSound.exe` (publish with `publish-app.bat`, run it by full path).
  PinVol is closed; config.txt uses `CabSoundSSF.txt` (original in `App\backups\config.txt.20261110-072121.bak`).
- Step D cabinet checks OK: take-over, import, keys + pop-up, rotation, level bar, volume step 1/2/5, restart
  remembers levels, include-write retry.
- **Step E done, owner-checked 2026-11-10:** tray → Open CabSound (or double-click): Now Playing, Tables, Calibration.
  Final review: 2 Important fixed (undo only reverts the window gesture; window edits send one value).
  Deferred minors: window centers on the cursor's monitor; state rebuilt while hidden; editing System doesn't
  re-apply volume for a running table not yet saved; slider value text can flicker mid-drag; +6 → +3 needs +2 first;
  edits queued after Exit are dropped; running table not yet saved can't be a copy target.
- Next: **owner runs the step F cabinet checks** — see "Step F" below.

## Exciter levels (fixed 2026-11-10, confirmed on the cabinet)
- Channel mapping resolved: voice check SL SR = front, RL RR = rear; rear L/R wiring fixed by owner; VPX `Sound3D = 5`.
- "Backwards" exciter levels = auto headroom (boosting the loudest group lowered all others). Now FIXED headroom
  = max calibration + boost limit, so each group moves only itself. Owner confirmed it works.
- Offsets now -10 cut / +3 boost (`SsfBoostLimitDb`, default 3). `ButtonPresses` (Core) holds the gesture +
  repeat logic (hold 17/18 for rear was tried, then replaced by PinVol's keys, see below).
- Overall level ~7 dB lower than PinVol era: owner to re-balance on the amp knobs (exciter/shaker up). Backbox
  calibration can rise for free (not the loudest group). If still quiet with knobs maxed: boost limit 0.
- Rows still above +3 front: "System" (+6), "VP.Nightmare Before Christmas" (+10); owner lowers them with buttons.
- Controls = PinVol's keys now (keyboard hook): Ctrl(magna)+F4/F5 rear, Ctrl+F9/F8 global, Ctrl+Enter night. Owner: all working.
- Shaker felt weakly: likely the two 90 Hz low cuts on SL SR RL RR in config.txt (amp builds the shaker from
  the exciter inputs). Owner: tune later (crossover, step I / bass routing result in PLAN.md).

## Remaining cabinet checks (plan task 9)
- Loudness after amp-up (~5 dB), Back to PinVol (config.txt hash must match the backup), Start with Windows + reboot.

## Step F: on-screen menu + display settings (code done + reviewed, awaiting cabinet checks)
- Branch `step-f/menu` (not merged). 320 tests pass. Spec: `docs/superpowers/specs/2026-11-10-step-f-menu-design.md`;
  plan: `docs/superpowers/plans/2026-11-10-step-f-menu.md`. Whole-branch review + fix wave done; no open Critical/Important.
- **Nothing is confirmed on the cabinet yet.** Open = Magna + Vol Up; menu keys held back from VPX; table paused via VPX `P`.
- Cabinet checklist (publish with `publish-app.bat`, start CabSound the normal way, e.g. Startup folder, same elevation as VPX/Popper):
  1. Pop-up (Vol Up in a table) in exactly the same place and size as before; `CabSound.json` now has "Overlays".
  2. In a VPX table: Magna + Vol Up opens the menu; table pauses after the magna is released (check VPX pauses on the injected P; check a flipper held while opening doesn't cause trouble, VPX may see Shift+P).
  3. Flippers move, magnas change (hear it); flippers/magna/Start do nothing in VPX while open; Start closes and resumes; no stuck magna; no flipper lag after closing.
  4. Vol Up closes; 15 s idle closes; Esc exit while open closes the menu without a stray P.
  5. Each row changes the sound; Reset needs two presses.
  6. Display page: rotation/position/size/opacity/monitor move the windows live; sample pop-up shows while editing the pop-up; Display tab in the window does the same with Preview; settings kept after restart.
  7. **OPEN DECISION (owner):** with the menu open in Popper (no table), PinOne also sends joystick buttons, which the key hook can't hold back, so flippers may scroll Popper and Start may launch a table. If so, choose: menu only while a table runs, or Vol Up as the only close key outside a table.
  8. Known limits: pause can get out of sync if a P is lost (fix with keyboard P); quitting CabSound from the tray while the menu has a table paused leaves it paused (resume tap skipped when VPX isn't in front); ball can drain between opening and magna release (trigger choice).
- After the checks: merge `step-f/menu` to `main`, then step G (Controls screen).
- Deferred minors (from the review ledger, not fixed):
  - Menu/session: open while open re-taps Pause (guard + test); missed key-up (secure desktop) swallows one later press, self-heals; ≤20 ms between opening key and SetActive(true) (paired, no stuck key); quitting with menu open never resumes (see limits); live OverlayMenu read on UI thread while input thread mutates (one stale frame); MenuWindow label catch-all `_ => "‹ Back"`; OpenMenu no-repeat special-cased twice (ButtonPresses.cs:34,51); stop-all-repeats loops the enum.
  - Overlay layout/settings: hand-edited `"Overlays": {}` gives null Popup/Menu (fall back to defaults); migration exact only if old box fits its monitor; unknown rotation silently treated as 0; Backbox and Along sign tested at 270 only; `data.Overlays ?? Defaults([])` computed twice; `DisplayOrDefault` dead code.
  - Pop-up: size in DIPs vs window in px (text shrinks if Windows scaling >100%, cabinet is 100%) plus stale "scaled 4K" comment; opacity 80% = alpha 204 vs old 208.
  - Startup: log says "migrated from PinVol" even when defaults used; first run saves twice (StartupFlow.cs).
  - OverlayMenu/Editor: dead line `if (Selected != Reset) ResetArmed=false`; IList-cast `IndexOf` (OverlayMenu, OverlayEditor:258) and `Rows()` exposes mutable static arrays; no reset-confirm test at exactly 3000 ms; missing tests (held-key repeat after close/reopen, two Ctrls one released, magna held at Open).
  - Display tab/preview: `Monitors.All()` on every ShowState; real ShowInfo during sample/preview ends it without restoring; EndPreview hides menu even if none shown; slider limits duplicate OverlayEditor constants; nudge sliders ±1000 vs engine ±monitor size (display only).
  - Other: `RepeatTimer` param still named `action`, summary says "button actions"; Probe `TestOverlay.cs` unused and Probe still prints menu-keys status; elevated VPX/Popper would block injected keys (run CabSound at the same level).
- Rules that still apply: TDD in Core; engine thread is the only writer (`Workers.Run`); pop-up/menu windows never
  take focus; never change VPX/Popper settings without backup + OK.

## Deferred minors from the 2026-11-11 review (not fixed)
- A `Copy:` line with only part of a Side/Rear swap (or extra assignments) is read as the full swap; extras aren't listed.
- "No low cuts found" note also shows when low cuts exist in a form CabSound can't read (`Filter 1:`, with `Q`, under `Channel: all`).
- Setting the one-time rattle-warning flag rewrites CabSound.txt once (same content).
- Tables tab: low-cut pickers stay clickable with several tables selected (the pick is ignored).
- Take-over preview shows the backup folder, not the backup file name (the file name is in CabSound.log).
- config.txt is CabSound's but CabSound.json was deleted/restored from an old copy: sound settings fall back to defaults (jack swap off) without a warning.
- Test gaps: LF/lower-case test compares only part of the result; Undo of a low cut doesn't check the file rewrite.
