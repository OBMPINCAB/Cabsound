# CabSound — handoff (2026-11-14)


## 2026-12-20: Joystick button 22 is the only control key — PUBLISHED 14:22, never tried on the cabinet
- Owner: no keys for table volume, backbox, front, rear, global or night mode; they change only in the on-screen menu
  (flippers/magna). Joystick button 22 (`ControlsSettings.DefaultMenuButton`, 1-based as the Controls tab shows it) opens the menu
  and a second press closes it (`ClosesMenu`, input loop in `Workers`). Vol Up/Down are no longer held back from Windows and
  Vol Up no longer closes the menu. Start still closes it. Old CabSound.json layouts migrate on load (`MigrateOldLayout`).
  881 tests. Backups `App\backups\CabSound.exe|json.20261220-142137.bak`.
- Open: cabinet check (one press opens, next closes and resumes the table; if button 22 does nothing, rebind it on the Controls
  tab: Popper numbers buttons from 0). Dead code left: `ControlLayouts.cs`, `Handle` cases for the removed actions.
Read `CLAUDE.md` and `PLAN.md` first. Specs/plans: `docs/superpowers/specs|plans/`.

## 2026-12-09: JAWS_50Th (10.9) script + DOF
- 10.9 sidecar `.vbs`: added the 4 flipper helpers it called but never defined, and the DOF events the config row expects
  (even = left side, odd = right). Backups `App\backups\JAWS_50Th_Anniversary.vbs.20261209-*.bak`.
- `C:\DirectOutput\dof-flasher-fix.ps1` now also fills the row's two speaker-ring columns after each config download
  (backups `C:\DirectOutput\backups\*20261209-220152*`). Open: owner's eye on the cabinet.
- 2026-12-11: 10.9 `[Controller] DOF*` were all 0 (no DOF from SoundFXDOF: flippers, slings, bumper, knocker); set to the 10.8
  values (Knocker 1, rest 2). Backup `App\backups\VPinballX-10.9.ini.20261211-155209.before-dof-settings.bak`. Open: owner's eye on Jaws.
- Open: ship's wheel "flashing oddly" (primitives `gouve` / `gouve001`, top left; cause unknown, owner to describe).

## 2026-12-09: launcher tick + Start fix PUBLISHED 21:45, not committed
- 10.9 rev 7267 swaps a menu-started table into the menu's player (log: "Table switch converted to in-place"), so
  CabSound took the game for the menu and held Start back. Fixed in `VpxLogTable`. 875 tests.
  Backups `App\backups\*.20261209-214503.bak`. Open: Start in a menu-started table on the cabinet.

## Launcher tick (2026-12-01): published 2026-12-09, not committed
- Light 3 kHz tick on the front exciters for each flipper/magna press in VPX 10.9's own launcher (first press only,
  not in tables/Popper/CabSound's menu). Sound tab: on/off + volume (default −24 dB). Spec/plan `2026-12-01-launcher-tick`.
- Open: cabinet check (one tick per press, right side, volume by ear; unplug the USB card
  in the launcher once: CabSound must keep working, keys included). Known: ticks may sound for ~2 s after a table
  starts (table check every 2 s). Final review fixes: no Stop() in PlaybackStopped (deadlock), hook never waits on a lock.

## Start here: stereo pass, batches of 5 tables (2026-11-14, end of session)
- Branch `tools/table-check` (off `step-f/menu`), all committed, kept as-is (owner: not merged, not pushed). 877 tests.
- Spec `docs/superpowers/specs/2026-11-14-table-stereo-restore-design.md`, plan `docs/superpowers/plans/2026-11-14-table-stereo-restore.md`.
  Loop: skill `table-sound-fix` (now **batches of 5**: one plan, one OK per batch; owner 2026-11-14). Log `docs/tables-sound-log.md`.
- **Measured:** VPX 10.8 places stereo (and 24-bit / float) table sounds exactly like mono; Windows plays L+R. The
  2026-11-13 mono step gave no SSF gain and made 2066 sounds in 80 tables ~6 dB quieter (memory `vpx-stereo-ssf`).
  Never make sounds mono again.
- Commands (from PowerShell: `& "C:\vPinball\CabSound\table-check.bat" <cmd> "<table.vpx>"`; from Git Bash cmd //c
  can't find the .bat): `stereo` (read-only report), `unmono` (stereo back), `check` (read-only findings),
  `table` / `backglass` (move sounds between Table output and the backbox), `restore`. All patches: VPX/Popper closed,
  verified copy, backup in App\backups, replace. Helpers `tools/ps/vpx-sounds.ps1`, `tools/ps/vpx-items.ps1` (read-only).
- **Done 2026-11-14 (79 tables, stereo restored + check reviewed; none heard on the cabinet except Batman 66 = good):**
  Batman 66, Apollo 13, Batman Dark Knight, Baywatch*, Beach Boys*, Blizzard of Ozz, Borderlands*, Dracula, BTILC,
  Centaur, Champion Pub*, Creature*, Crystal Palace*, Darkest Dungeon, Dr. Dude, Elvira, Fireworks Mania,
  Fish Tales, Futurama, GameOfDog, Ghostbusters, Gilligan's Island* (new sidecar: ramp arm + turntable motor placed),
  Godzilla, Goldeneye* (magnets placed + 3 silent sounds pointed at existing), Harley Davidson* (centre post + bike
  motor placed), Harry Potter, Hook, Ice Cold Beer, Indiana Jones, John Wick* (ramp rolling x3, knocker placed),
  JPs Space Cadet (stereo now too), Jurassic Park* (duplicate T-Rex swallow removed), King Kong* (33 silent sounds ->
  the table's Fleep sounds: rollovers, standups, ramp ends, cage), Last Action Hero* (crane motor placed), Lethal Weapon 3*
  (spinners placed; new roll-clips 5 plastic rolling, not changed), Lord of the Rings, Metallica, Monster Bash* (the
  2026-11-12 "SSF fixes.txt" now applied as a sidecar; 9 old mono sounds stay), NBA Fastbreak, Nightmare Before
  Christmas* (knocker placed), No Fear, Nudge Test, Pinball Magic, Pirates, Red and Ted's (new roll-clips 6, not
  changed), Ripley's, Rollercoaster Tycoon, RollerGames, Scared Stiff, Shooting The Rapids* (knockers, autoplay
  plunger, wheel rubber placed), Simpsons, South Park, Spider-Man, Star Fox* (knocker), Star Trek LE* (ball release),
  Star Trek TNG, Star Wars DE* (knocker, missing apron bounce), Star Wars Trilogy* (TIE + cannon placed), StarCraft
  (stereo now too), Stranger Things* (knocker), Super Mario* (8 solenoids placed), Swords of Fury. New roll-clips (not
  changed): Shooting The Rapids 13, South Park 14, Star Trek LE 5, Stranger Things 1, Super Mario 5.
  **Starship Troopers: the table is GONE from the Tables folder** (no .vpx/.ini/.directb2s; only the 13 Nov backup in
  App\backups). Owner 2026-11-14: leave it out, do not restore.
  Then TMNT, Terminator 2, The Addams Family* (diverter + Thing grab placed), The Goonies* (14 lines: knockers, pop-up
  post, VUKs), The Matrix. Note: the tool also refuses while PinUpMenuSetup (Popper setup) is open.
  Then The Shadow* (balldropa -> balldrop, ramp stops), Theatre of Magic, Time Machine* (kickback, ramp stops; script has
  mixed line breaks: edit by text), Tom and Jerry* (knocker), Torpedo Alley* (sinking ship). New roll-clips: Shadow 2.
  Then Transformers Pro, Tron Legacy* (disc loop, target bank, launch rollover), Twilight Zone, White Water* (VUK,
  Bigfoot diverter), World Cup Soccer. New roll-clips: White Water 3.
  Checked 2026-11-14 (owner asked): the missing-sound check ignores case (byName OrdinalIgnoreCase); a line is flagged
  if ANY sound on it is missing (e.g. InitExitSnd 2nd sound "Solenoid"). Since then `check` prints the sound per line:
  `line 160 ("Solenoid"): ...` (TableSoundReport.Detail; 877 tests). Lesson for loops placed with a helper: keep
  UseExisting when the original PlaySound had it (Tron spindisc), else a re-trigger can double the loop.
  Owner to listen: John Wick Fx_wick1-11 (on Table output; voices -> backbox?).
  (* = sidecar script fixes too; details and backups per row in the log.)
  New after unmono: `roll-clips` on GameOfDog (16) and Gilligan's (11) rolling sounds; not changed (played like this
  before the mono step); owner to listen, then decide on lowering the rolling volume in the script.
  Scratch helper for line edits + compile check: scratchpad `patch.ps1` (not in the repo; rebuild if lost).
  Then World Poker Tour, X-Files* (trap door, file-cabinet motor). **STEREO PASS COMPLETE (79 tables, 2026-11-14):**
  every table in `docs/tables-stereo-report.md` has its stereo back, except Starship Troopers (gone) and Monster Bash's
  9 old mono sounds.
- **Never-mono tables (21):** 12 have their own sidecar (skipped by the rules), 2 are test tables. Done 2026-11-14:
  Dark Chaos (nothing: GLF bus names are a check false positive), Mission Impossible* (music clip to the backbox, duplicate
  shotgun, knocker, rolling x3), No Good Gofers* (metalhit2 -> Metal_Touch), Radical* (34 placements, pre-SSF script).
  **Mass Effect: NOT changed, owner to answer**: its Fleep mech sounds are not in the table (slings/flippers/bumpers
  likely silent; WIP script). Fix would be its own task.
  Then Rocky Legends* (knocker) and Tales of the Arabian Nights* (lock kick fx_kicker2 -> fx_kicker). **TABLE LOOP
  COMPLETE (2026-11-14):** every table worked through except Mass Effect (owner to answer) and the 12 own-sidecar tables.
- **Next action:** the owner's ear on the cabinet (roll-clips list,
  Fireworks Mania/StarCraft/John Wick open questions). Check VPX/Popper/PinUpMenuSetup are closed right before each
  patch step (2026-11-14: VPX was opened mid-apply).
- **Answered 2026-11-14 (owner): backbox sounds do NOT drive the sub/shaker.** Impact effects stay on the table; only
  voices/callouts/music on the backbox. New `table` command (Core `SoundOutputMove`, 5 tests) moves sounds back.
  Reviewed: Fireworks Mania (9 explosions back on the table), Space Cadet (nothing moved: sc_* are electronic blips on
  top of the table's own mech sounds), StarCraft (SFX_hit, SFX_GunFire back). **Waiting for the owner's ear:** Fireworks
  Mania 13 game sounds, StarCraft 22 unit deaths + SpeciesTracker (lists in the log rows).
- Known gaps of `check` (spec): it does not judge the right object for a placement, nor table vs backbox. Read the
  flagged lines. Idea from this session: StarCraft `SFX_hit` (BWalls_Hit) could be placed at the ball.
- Notes: Monster Bash keeps 9 sounds mono (already mono on 13 Nov from an earlier, unknown change; left alone).
  Clip flags in the report ("over full scale when VPX adds L+R") played like this before the mono step: listen.
- Deferred minors from the final review: a mono'd sound later replaced by non-wav / other stereo vanishes from the
  report; re-released table with the same name lists many "not at the same place"; unreadable backup reported against
  the table; no 3-backup PlanAll test; `restore` command has no Core test.
## Table sound scanner: BUILT 2026-11-13, branch `tools/table-check` (off `step-f/menu`), NOT committed
- Owner wants the Batman 66 sound/SSF fixes applied to many tables, one table at a time with approval.
- `table-check.bat scan` (read-only, ~30 s for 102 tables): every .vpx/.fpt in the VPX + FP Tables folders, worst first,
  with "not scanned" reasons and "changed before" (App\backups names, CabSound sidecar header). Report file
  `table-check-<stamp>.txt` (git-ignored). Reads the script from GameData "CODE" (same bytes as -ExtractVBS); a sidecar
  .vbs wins when present.
- Checks: stereo 16-bit Table sounds, stereo it can't convert, missing sounds, `Vol(ball)+X`, table sounds with no fade
  (cabinet sounds nudge/coin/start/shaker/tilt excluded), no fade anywhere (pre-SSF), knocker on Backglass, roll x>=5.
  Text checks only: they flag, the fix is decided per table.
- `mono <table>` (REMOVED 2026-11-14, see above; same safety path now used by `unmono`): refused while VPX/Popper run; patched copy in %TEMP%, checks only the intended sound streams changed,
  runs VPX -ExtractVBS on the copy (no hash error, same script), then backup + replace. Output on Batman 66 was
  byte-identical to the manual patch.
- Script fixes (sidecar .vbs) are still by hand per table. Batman 66 done 2026-11-13 (mono + sidecar), not yet heard on the cabinet.
- **Later 2026-11-13:** per-table loop = skill `.claude/skills/table-sound-fix` + log `docs/tables-sound-log.md` (every
  table, status, backups, what is left). Scanner learned: wrapper chains, dead duplicate subs (last definition wins),
  Const sound names, `_` continuations, cabinet sounds (nudge/coin/start/shaker/tilt) are not "unplaced".
  New `backglass <table> <name|prefix*>` moves Table-output callouts to the backbox (StarCraft). Owner rules: skip tables
  that already have a sidecar (12 Nov ones too); by hand: Spider-Man, Elvira, Red and Ted's, StarCraft, Harry Potter,
  Darkest Dungeon, NBA Fastbreak, Ghostbusters, The Matrix. Then the owner asked for **auto mode** on all the rest
  (mono + mechanical sidecar rules only, see the skill); results go into the log as `done ... (auto)` + "review: ...".
  Nothing heard on the cabinet yet. Next: review pass in a fresh chat, a few tables at a time; (24-bit mono support: obsolete, stereo is fine 2026-11-14)
  (VUKEnter/VUKOut etc.) is an open idea.
- **2026-11-14 review pass started** (log rows `done ... (review)`): Space Cadet, South Park, Fireworks Mania, GameOfDog.
  Found: auto mode had put game effects at the ball (Space Cadet sc_*, Fireworks Mania). New `restore <table> <backup.vpx>
  <patterns>` command (audio back from a backup, output kept; `VpxSound.WithAudioFrom`, 2 tests, 841 pass): used to give
  7 backbox game sounds in Fireworks Mania their stereo back. **Owner to check on the cabinet first (Fireworks Mania):**
  are backbox effects loud enough (backbox often at -10), and do they still drive the sub/shaker? If not, impact effects
  should stay on the table (mono) and only voices/music go to the backbox. Next table in the review: Stranger Things.

## Start here (session of 2026-11-12, second part, stopped at this point)
- Branch `step-f/menu`. **Calibration wizard + exciter limit check: BUILT, committed, PUBLISHED 2026-11-12 12:24, nothing seen or
  heard on the cabinet.** Then the menu "Save / reset" page (below), then the speaker check (next section). 758 tests.
  Working tree clean at the 16:09 publish (the `System.Speech` line is committed; the speaker check uses it).
- **Published 2026-11-12 12:24** (owner's OK): wizard, exciter limit check, menu "Save / reset" page, enhancements check.
  Backups `App\backups\*.20261112-122410.bak` (exe, json, CabSound.txt). CabSound was force-closed with JAWS open in
  VPX; the new build started, found the table, and wrote the same CabSound.txt.
- **Next action: the owner's cabinet checks below.** Not done: a fresh-context code review (only the author's own
  read; see "Calibration wizard" below).

## Speaker check at the owner's pace + turning cabinet windows: BUILT 2026-11-12 evening, PUBLISHED 20:13, never seen
- **Published 2026-11-12 20:13** (owner's OK; no table running; CabSound ignored the normal close and was force-closed).
  786 tests passed before the publish. Backups `App\backups\*.20261112-201343.bak` (exe, json, CabSound.txt). New build
  started clean (Equalizer APO: Active, "Table: System"); `CabSound.txt` unchanged, jack swap OFF. The 16:09 build had
  been restarted at 16:12 (by whom unknown). **Next action: the owner's 8 cabinet checks below.**
Spec `docs/superpowers/specs/2026-11-12-speaker-check-own-pace-design.md`, plan
`docs/superpowers/plans/2026-11-12-speaker-check-own-pace.md` (owner approved both). 786 tests, App + Probe 0 warnings.
- **Review:** one fresh reviewer on the whole change ("with fixes"). Fixed: "(stopped)" stayed after Play again; a
  window turned 90° / 180° jumped when its content changed height (now the bar stays put, `ToolWindowLayout.AfterResize`).
  Deferred minors: first placement uses the size before the first step is drawn (centre lands a bit off); Rotate does
  not keep the window on screen near an edge; `CalibrationView` doc comment of `StartSession` now sits above
  `SavePlace`; place saved as a truncated cast (NaN if closed before shown; practically unreachable).
- **Why:** owner after the 16:09 publish: the blind check "goes too fast"; wants his own pace, then say right / wrong /
  not heard. Also: the windows must be turnable to read them standing at the front of the cabinet.
- **Speaker check step 2 now:** names the speaker ("Now playing: Front left (near you)"), fixed order (backbox L R, front
  L R, rear L R), plays until Next. Radio buttons Right place / Wrong place / Not heard; "Wrong place" shows the six
  place buttons ("Where did you hear it?", its own place greyed). Next is grey until the answer is complete. Back keeps
  the mark. Stop silences, Play again restarts. Sound slower: clacks 300 ms apart, 3 s gap. Verdict and jack swap fix
  unchanged ("Front and rear exchanged" needs the four exciters marked Wrong with the other end picked).
- **Turning windows:** speaker check, calibration wizard, exciter limit check have no Windows title bar but an own bar
  (title, **Rotate** = 90° clockwise, **X** = Cancel), turned with the content; drag the bar to move. One shared
  rotation + place (`CabSound.json` `ToolWindow`), saved when a window closes; place no longer on a screen → centre of
  the main screen. Esc still does not close.
- **Code:** Core `SpeakerCheck` (`SpeakerMark`, `MarkRight/MarkWrong/MarkNotHeard/HeardAt`, `Stop/Play`, `CanGoNext`),
  `SpeakerCheckSound` timing, `ToolWindowLayout`, `ToolWindowPlace`, engine `SaveToolWindowPlace`; App `ToolWindowFrame`,
  the three windows, `SoundView`, `CalibrationView`.
- **Decided while building:** radio buttons act on Click; a stopped speaker shows "(stopped)"; the frame remembers the
  last place in the running app too (wizard → limit check opens before the engine state catches up); plain grey border.
- **Not unit-tested:** the windows and `ToolWindowFrame`. **Never started**, not even on this PC (the published
  CabSound was running; a second one would hook the same keys and write the same Equalizer APO file).
- **Known limits:** Windows' message boxes stay upright; the mouse moves the screen's way on a turned window; a
  drop-down or tooltip inside a turned window not seen yet; the place is in WPF units = pixels at 100 % scaling.
- **Cabinet checks (owner), replace speaker check checks 3 and 4 below:**
  1. Each speaker is named and plays until Next; nothing moves by itself; the pace feels right.
  2. Six times "Right place" ends "All correct".
  3. Jack swap ticked first: mark the four exciters "Wrong place" with the place heard → "Front and rear exchanged",
     the fix unticks it, the next run is all correct.
  4. Back shows the earlier mark; Stop silences; Play again restarts.
  5. Each of the three windows: Rotate turns it 90° per press; buttons, sliders and typing a reading still work.
  6. Drag one to the playfield screen, close, open again: same place and rotation; the other two open there too.
  7. X = Cancel: table sound and volume as before. Text readable from the playing position (say if too small).
  8. Turned 90° and 180°: click "Wrong place" (the places appear) and step through the wizard: the bar and the
     buttons you just used stay where they were.

## Speaker check ("in-app voice check"): BUILT 2026-11-12, PUBLISHED 16:09, never seen or heard
- **Published 2026-11-12 16:09** (owner's OK; no table running; CabSound ignored the normal close and was
  force-closed). 758 tests passed before the publish. Backups `App\backups\*.20261112-160943.bak` (exe, json,
  CabSound.txt). New build started clean (Equalizer APO: Active, "Table: System"); `CabSound.txt` unchanged, jack
  swap still OFF. **Next action: the owner's six cabinet checks below.**

Spec `docs/superpowers/specs/2026-11-12-speaker-check-design.md`, plan `docs/superpowers/plans/2026-11-12-speaker-check.md`
(owner approved both in chat; built in the session, one commit per task). 758 tests, App + Probe build 0 warnings.
- **New for the owner:** Sound tab → **"Check the speakers…"** with the last result under it. Three steps: Prepare
  (sound on both backbox speakers, set the volume), six speakers in a random order ("Where do you hear it?", six
  place buttons, Play again, Not heard, Back), Result (verdict, the six lines, Check again). When front and rear are
  exchanged it offers to switch the jack swap, runs again, and offers "Switch it back" if that run is not all correct.
- **Test sound:** three clacks, pause, the word "here" (Windows speech; Probe `word` says speech is OK here, 0.26 s),
  −12 dBFS peak, repeats every 1.5 s. Groups play at the calibrated balance (trial −22 / 0 / 0, written −28 / −6 / −6).
- **Code:** Core `SpeakerCheckSound`, `Speakers`, `SpeakerVerdict`, `SpeakerCheck`, data `SpeakerCheck`
  (`SpeakerCheckResult`), engine `SaveSpeakerCheck`; Platform `SpokenWord`; App `SpeakerCheckWindow`,
  `CalibrationSession.PlaySamples / SaveSpeakerCheck / SetJackSwap`, `SoundView`. It runs in the engine's
  calibration mode. The start-up "driver changed" message now points to the button.
- **Decided while building:** Probe `word` mode added; the three shared session messages say "window" / "this"
  instead of "calibration"; trial levels are written only when they change; the jack-swap box on the Sound tab is
  greyed while the check is open; changing the sound settings in calibration mode already worked (tests pin it).
- **Review:** only the author's own read (no fresh reviewer). Not unit-tested: the window, `SpokenWord`, the wiring.
- **Deferred minors:** the very first clack can play before the trial levels are written (backbox briefly at the
  flat level, volume 10 %); Undo in the main window while the check is open can leave the window's idea of the jack
  swap stale; the word is not filtered (its low part may still travel through the cabinet: the clacks are what counts).
- **Cabinet checks (owner):**
  1. The button refuses while a table runs.
  2. Prepare: clacks + "here" on both backbox speakers; the slider changes the loudness.
  3. A normal run ends "All correct"; the Sound tab shows the date. If not: tell Claude the six lines (also in the log).
  4. Tick the jack swap first, then run: "Front and rear exciters are exchanged", the fix unticks it, the next run is
     all correct.
  5. Cancel in the middle: Popper's volume and levels are as before.
  6. A table started while the window is open closes it with a message.
- This check also answers the open flipper question (right flipper heard at the left rear, 2026-11-12 15:30): the
  measured signal was right (both flippers on the front pair only, 4–5 dB left/right apart in VPX mode 4).

## 2026-11-12 12:38: no table sound = Visual Pinball at 0% in Windows' volume mixer
- Owner: sound in Popper, none in a table. Cause: Windows' per-program volume for `VPinballX64.exe` on the USB card
  was about 0% (saved 2026-11-12 08:54:46, during the JAWS session; who set it is unknown, the value was not an
  exact 0). CabSound's files, levels and the card volume were fine.
- Fixed with the owner's OK: saved value set to 100% in the registry with VPX closed (`HKCU\Software\Microsoft\
  Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore\394c0f4f_0`, value `3`, float at byte 8). Backup
  `App\backups\VPX-mixer-volume.20261112-124310.reg`. **Not heard yet: owner starts a table.**
- **PUBLISHED 2026-11-12 15:24** (owner's OK; CabSound force-closed, no table running; backups
  `App\backups\*.20261112-152445.bak`). New build started clean, no "Volume mixer check failed" line. The fix itself
  has not been seen working: no program was turned down at that moment. Not committed.
- **Built (715 tests, App + Probe build clean):** every 2 s the engine thread checks
  the card's volume mixer; a pinball program (process name starts with `VPinballX`, `Future Pinball`, `PinUp`) that
  is under 100% or muted is set to 100% / unmuted, with a log line and a tray message. Owner chose "fix and log" and
  "all pinball programs". Core `ProgramVolumes` (+ tests), Platform `ProgramVolumeFix`, `EngineOutput.FixProgramVolumes`,
  `Workers(engine, checkPrograms)`. Not unit-tested: the Platform part and the wiring. Never run on the cabinet.
- **Also found:** `Sound.JacksSwapped` was `true` at 12:38 (was `false` in the 10:07 backup). Owner set it back:
  OFF again at 15:22 (`CabSound.json` and `CabSound.txt` checked).
- **Owner 2026-11-12 15:25: VPX `Sound3D = 4` is his choice** ("7.1 surround (front is rear, back is side, backbox
  is front)", saved 14:01): sounds the best. Not a fault any more; the earlier "VPX went back to 4" notes were about
  mode 5 being wanted then. Not asked yet: where he hears the flippers with 4 + swap OFF.

## Menu "Save / reset" page (built 2026-11-12 after the wizard, published 12:24; 696 tests)
Owner asked: go back to the default easily, change the default from the menu, save a preset from the menu, and put
one good preset on all tables while still adjusting single tables. Owner chose action rows (not check boxes) and
"keep own adjustments".
- Main page: the "Reset table" row is replaced by **"Save / reset ›"** (still 11 rows). It opens a page with:
  - **Back to preset**: this table's own adjustments and own low cuts cleared; volume and preset kept.
  - **Save sound to preset**: the table's preset takes what the table gets now (levels within the limits, low cuts);
    the table's own adjustment goes to 0, so it sounds the same. Other tables on that preset follow.
  - **All tables on preset**: every row (System too, so new tables follow) moves to the running table's preset; own
    adjustments kept.
  - **Reset table** (as before: also System volume), **‹ Back**.
- Each needs two presses within 3 s (orange "Press again…"). The three new ones set an undo point (Undo in the window).
- Code: `OverlayMenu` (`MenuPage.Save`, `Armed`), engine `BackToPreset` / `SaveToPreset` / `PutAllOnPreset`,
  `MenuWindow` labels. Volume is not part of a preset.
- **Cabinet checks (owner):** the page opens and fits its box; each row turns orange on the first press and acts on
  the second; "Save sound to preset" leaves this table's sound unchanged and the Presets tab shows the new values;
  "All tables on preset" shows in the Tables tab's Preset column; Undo in the window brings each back.
- Not built: no "Saved" confirmation text after the second press (the row goes back to showing the preset name).

## Calibration wizard + exciter limit check (built 2026-11-12, published 12:24)
Spec `docs/superpowers/specs/2026-11-12-calibration-wizard-design.md`, plan
`docs/superpowers/plans/2026-11-12-calibration-wizard.md` (owner said OK 2026-11-12; built in the session).
- **New for the owner:** Calibration tab: buttons "Calibrate with a phone meter…" and "Find the exciter limit…", and
  two status lines (date of the last wizard run, "(changed by hand since)", lowest clean exciter cut).
  Probe: `noise level|low backbox|front|rear [seconds]`.
- **Code:** Core `BandNoise`, `CalibrationMath`, `CalibrationWizard` + `CalibrationPlay`, `ExciterLimitCheck`,
  engine calibration mode (`BeginCalibration` / `SetCalibrationTrial` / `SetCalibrationVolume` / `EndCalibration` /
  `SaveExciterLimit`), `EqApoFile.BuildCalibration`, `LowCutChoices.IsRisky(.., limit)` + `ProtectiveOrder`, data
  fields `CalibratedOn` / `CalibratedValues` / `ExciterLimit`. Platform `NoisePlayer`, `SamplePlayback`. App
  `CalibrationSession`, `CalibrationWizardWindow`, `ExciterLimitWindow`, `CalibrationView`.
- **Decided while building (differs from or adds to the plan):**
  - Left/right step has an extra button "Repeat the pair".
  - Back keeps the single reading of the step you arrive at; fine trim, check and left/right start again at reading 1.
  - Esc does not cancel either window (Cancel and the X do). Enter in an empty reading box = Next.
  - While a window is open, nothing else changes the Windows volume (window edits, Undo, night mode).
  - Undo after Apply also brings back the earlier calibration date.
  - **Not built: a failed write of `CabSound.txt` does not stop the window** (spec says it should); the tray warning
    shows as today. Needs the write result passed back through the engine.
  - Readings are written to `CabSound.log` on Apply and also when "Keep the old values" was chosen; not on Cancel.
- **Review:** only the author's own read against the plan's Review Focus (all five have tests). No fresh reviewer ran.
- **Cabinet checks (owner, nothing confirmed yet):**
  0. Probe `noise level front 5`: a soft hiss from the front exciters only (no CabSound needed; makes sound).
  1. Both buttons refuse to start while a table runs and when audio enhancements are off.
  2. Wizard step 2: noise only from the front exciters, starts quiet, the slider makes it louder.
  3. Steps 3 and 4: noise only from the backbox / only from the rear exciters; the amp knobs change the reading.
  4. Step 5: nine readings go smoothly (type, Enter, next group plays); a deliberately wrong reading asks for an
     extra round.
  5. Step 7: each of the six speakers plays alone, in the place its name says; the differences are shown; Skip works.
     Step 6 passes; Apply; the Calibration tab shows the new numbers and the date; Undo brings the old ones back.
  6. Cancel in the middle: table sound and volume are as before.
  7. A table sounds balanced afterwards; overall loudness set with Master.
  8. Limit check: low noise on front then rear exciters, each step audibly lower; Rattle ends the group; the result
     is shown on the Calibration tab and the "(listen for rattle)" label follows it.
  9. Also watch: a table started while a window is open closes it with a message; exit CabSound with a window open,
     then `CabSound.txt` holds the normal levels.
- **Deferred minors (not fixed):**
  - Rattle warning texts still say "under 60 Hz" when a measured limit exists (`LowCutPicker.RattleWarning`, Presets tab help).
  - A refused entry on a step that already has a reading leaves Next enabled with the old reading.
  - The on-screen menu can still open while calibrating (its rows do nothing).
  - Noise can go on for up to 2 s after a table starts (table detection polls every 2 s).
  - The wizard window stays open when the main window is hidden.
  - The "unreliable" note of a left/right pair disappears when the next pair starts.
  - The volume slider can still be moved after step 2 (the text says not to).
  - Not unit-tested, as the spec says: both windows, `CalibrationSession`, `NoisePlayer`.
- **Owner's decisions today:** cabinet checks may wait until after the next build; he will start fresh and readjust
  all tables when the app is complete, so "tune by ear" checks wait until then.
- **Cabinet checks, state:**
  - Done: sound fine after the presets migration (with Equalizer APO on), level keys work, 11 menu rows fit.
  - Quick one still open: a PuP-pack table plays its PuP sound through the cabinet (`SoundDeviceIndex64` 5 → 4).
  - After the next build: Presets tab edits heard; "Put on preset…" + Undo; menu "Preset" row kept after restart;
    own low cut kept on preset change; orange at a limit; Step F Part 6 (Display) and Part 7 (restart / reboot);
    the enhancements warning once published.
  - At the fresh start: amp re-balance (before the wizard is used), click on level change, rattle, low cuts kept.
- Later specs, in order: in-app voice check, troubleshooting screen. Left/right correction per speaker only if the
  wizard's left/right check shows 2 dB or more.

## 2026-11-12: levels did nothing = Windows "audio enhancements" off (fixed by the owner)
- Owner 05:00: level keys / low cuts changed nothing; table volume and master volume worked. `CabSound.txt` was
  written correctly. Cause: the card's `FxProperties` value `{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},5` = 1
  ("disable all enhancements"): Windows then loads no effect, Equalizer APO is bypassed. Owner set Audio enhancements
  to on (Windows Settings → System → Sound → the card); levels work again. The owner had switched it off himself while chasing the flipper spread (2026-11-11, between about
  18:00 and 20:00), not knowing Equalizer APO needs it (the audit below listed "enhancements off" as OK: that was wrong, and
  "higher fidelity now" may have been the bypass). Anything judged by ear after that moment was heard without
  Equalizer APO (possibly the 17 per-table low cuts, the 20:09 cabinet low-cut tries, calibration backbox −12).
- **Built (473 tests, NOT published, NOT committed):** new status `EqApoStatus.EnhancementsOff`. The decision and the
  warning texts moved to Core (`EqApoHealth.Status` / `Warning`, tests `EqApoHealthTests`); the Platform's `EqApoCheck`
  only reads the registry. Start-up logs "Equalizer APO: EnhancementsOff" and shows the tray warning; Probe `eqapo`
  prints it too (now "Active" on the cabinet).
- Limits: checked at start-up only (switched off while CabSound runs = not noticed until the next start); the warning
  is a tray balloon (easy to miss at boot); the EnhancementsOff path was not seen on the real cabinet (unit tests only).
- Presets cabinet check 1: owner 2026-11-12, with Equalizer APO back on: "the sound is fine now", level keys work.
  Owner also confirmed: **all 11 menu rows fit the box** (part of check 4).
  **Owner's plan: start fresh and readjust all tables when the app is complete**, so per-table listening checks wait.

- Calibration wizard, decided with the owner 2026-11-12: goal = equal loudness on a phone meter; amp knobs first,
  then a typed fine trim and a verify round; keyboard and mouse; optional left/right check (report only); optional
  "Find the exciter limit…" check that only drives the rattle warning. Details: the spec.

## Sound system audit (2026-11-11 evening, read-only, nothing changed)
- Owner: "higher fidelity now". Found: (1) C-Media driver output is 8 ch / 48 kHz / **24-bit** (Microsoft's driver: 16-bit);
  (2) since 14:12 the owner set per-table low cuts on 17 of 171 tables, mostly **Exciter low cut Off + Backbox one 90 Hz**
  (full-range exciters, amp gets bass for sub + shaker); the other 154 tables still use the cabinet default 2× 90 Hz;
  (3) Calibration backbox -10 → -12.
- OK as is: Equalizer APO Active (config.txt = one Include), Windows speaker setup 7.1 with Center/Sub unticked,
  enhancements off, driver DSP off (`EnableXear3D`, `BassManagement`, `SideRearXchg`, `FrontRearXchg` all 0),
  VPX `Sound3D = 5` (VPX itself saved 5 at 19:44), VPinMAME 48000 Hz on all ROMs, PuP volumes 100.
- **Changed with the owner's OK (evening):** `PinUpPlayer.ini` `SoundDeviceIndex64` 5 → 4. 5 meant "4 - LG TV SSCR2" in
  PuP's own list (`pupSoundIndex.txt`); the USB card is 4 (2 = Windows default, also the USB card). Likely shifted by
  the driver change. Backup: `App\backups\PinUpPlayer.ini.*.bak`. Not heard yet: owner checks a PuP-pack table. If a
  driver change reorders the list again, re-check `pupSoundIndex.txt`.
- **DONE 19:59 (published to `App`, NOT committed, 405 tests): cabinet low cut per group.** Sound tab: the Original /
  Gentle radio buttons are replaced by two lists, "Backbox (sub)" and "Exciters (shaker)": Two 90 Hz cuts (original) /
  120 / 90 / 60 / 40 Hz / Off (`SoundSettings.BackboxCut` / `ExciterCut`, `LowCutChoices.SetCabinet`). Table pickers
  and the menu rows show "Cabinet default (…)" with the current default; a table on the default with a risky cabinet
  exciter cut shows "(listen for rattle)". Backups `App\backups\*.20261111-195933.bak`. The cabinet default itself is
  unchanged (still 2× 90 Hz): the owner picks it. **Owner checks:** Sound tab shows the two lists; picking one changes
  the sound on a table without its own cut and is kept after a restart; first exciter pick under 60 Hz warns once.
  Not seen on screen by Claude. Unused so far: `LowCutChoices.LevelSum`, the `System.Speech` package in Platform.
- **20:09 (published, not committed, 406 tests):** two more cabinet low cuts to experiment with, **150 Hz** and
  **50 Hz** (`LowCutChoices.CabinetChoices`; cabinet lists only, a table's own list is unchanged).
- **20:03, owner asked: all tables reset** (edited `CabSound.json` with CabSound closed): Backbox / Front / Rear / Sub
  = 0 and both low cuts = Cabinet default on all 168 table rows (150 changed). Kept: every table's Volume / Volume2,
  the rows System, Visual Pinball, PinUP Popper, calibration, all settings. Undo = copy
  `App\backups\CabSound.json.20261111-200300-before-reset.bak` over `App\CabSound.json` with CabSound closed.
- **PRESETS BUILT AND PUBLISHED 2026-11-11 20:54** (spec `docs/superpowers/specs/2026-11-11-presets-design.md`, plan
  `docs/superpowers/plans/2026-11-11-presets.md`; 460 tests; committed on `step-f/menu`; whole-change review done,
  3 Important findings fixed). Migration ran on the cabinet: 6 presets (all "two 90 Hz cuts", levels 0), all 171 rows
  on Default, boost limit 3 → 6, every written level exactly 3 dB lower (System row: −22/0/0 → −25/−3/−3), table
  levels unchanged. Backups: `App\backups\*.20261111-205406.bak` (exe, json, txt before the publish) and
  `CabSound.json.20261111-205413.bak` (made by the migration itself).
  - What is new for the owner: **Presets tab** (list of six + editor: name, 3 levels, 2 low cuts, Copy values from…,
    Undo); **Tables tab**: Preset column, preset picker, "Select all", "Put on preset…" (tick box clears the tables'
    own adjustments); **Now Playing**: preset picker, each level shows "preset +2, table +1 = +3 dB; written …";
    **menu**: new row "Preset" (second row, 11 rows now); **Sound tab**: low-cut lists gone (they are in the presets),
    new "Re-balance the amp…" button. The guide window opened once after this update.
  - Rules: preset + table adjustment is held within −10 … +6; a button press that would go past a limit does nothing;
    a stored sum beyond a limit (old import, or after switching preset) is pulled in on the first press back.
  - **Cabinet checks (owner, nothing confirmed yet):**
    1. Two or three tables: same sound as before, only about 3 dB quieter. Then follow the amp guide (Sound tab).
    2. Presets tab: rename a preset, change a level and a low cut → heard on a running table that is on that preset.
    3. Tables tab: Select all → Put on preset… with the tick box → all tables follow; Undo brings everything back.
    4. Menu in a table: "Preset" row steps through the six names, sound changes at once, **11 rows still fit the box**,
       kept after a restart.
    5. A table with its own low cut keeps it when its preset changes.
    6. Level at a limit shows orange, in the menu and in the window ("= +6 dB (limit)").
  - **Do not start an older CabSound.exe from `App\backups` on this data:** it saves without presets, and the next
    start of the new exe would make fresh presets (all preset work lost). Restore the matching CabSound.json with it.
  - Deferred minors from the review (not fixed): start-up presets step has no test (App layer); `"Presets": []` in a
    hand-edited file skips the boost-limit change and a null entry stops start-up; no limit colour when only the
    table's own adjustment is at its own limit; a gesture that changes nothing replaces the undo point; the name box
    keeps the typed text until it loses focus; "Copy levels to…" also copies the preset (confirm text says "levels");
    "Re-balance the amp…" opens a new window per click; guide intro always says "3 dB quieter"; settings Undo on the
    Presets tab also restores calibration / global / night volume taken at the same moment.
  - Next (each with its own spec): calibration wizard, troubleshooting screen.
- **Owner wants (history of the request):** up to 6 presets that cover all tables + "set all to default",
  then fine tuning per table; and a robust calibration. Proposal given 2026-11-11: level = calibration + preset +
  small table offset; preset = Backbox / Front / Rear dB + both low cuts; calibration with band-limited noise,
  repeated readings, spread check, amp-knob advice when a group needs a big cut.
- Backbox runs at -22 dB digital (16-bit DAC chip): better to lower it on the amp and raise the calibration.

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
  **2026-11-11 12:30:** owner reported it again; `Sound3D` was back on 4 (file saved 12:28 when the VPX editor closed,
  cause unknown). Set to 5 again with the owner's OK (backup `App\backups\VPinballX.ini.20261111-123219.bak`, one byte
  changed). VPX wrote 4 back twice (it saves its settings on close; the Audio Options dialog showed 4); set to 5 a
  third time 12:46 with VPX closed (backup `...20261111-124625.bak`), dialog then showed "SSF (enhanced)" and it stuck.
  **Measured 13:00 (new Probe `listen` mode = per-channel loopback levels, post Equalizer APO; uncommitted), mode 5,
  jack swap ON, World Cup Soccer, 22 flips:** one flipper = rear-right exciter −3 dBFS, front-right −14, nothing left;
  the other = rear-left −3, rear-right −10, nothing front. No flipper signal on the backbox channels. So VPX sends
  flippers mainly to its Rear (RL RR) channel pair (SSF standard: Rear channels = player end), and with the jack swap
  ON those reach the exciters near the backbox. Next: owner unticks the jack swap and flips again (expect flippers on
  the front exciters); if confirmed, CabSound's Front/Rear groups and the voice check labels must follow VPX
  (Front exciters = RL RR channels). Loopback names: captured RL RR = front exciters, SL SR = rear (swap ON).
  **13:11 owner unticked the jack swap (still OFF).** Voice check 13:20 with VPX's layout (front voices on RL RR = ch 4 5,
  rear voices on SL SR = ch 6 7): owner says **locations are good**, so with the swap OFF the Rear channels reach the
  front exciters = what VPX expects. **New problem since about 12:50: every voice/flipper also comes, echo-like, from all
  backbox speakers and exciters.** Loopback (tone on one channel, 13:25) is clean after Equalizer APO: one channel in,
  one out; no other Windows effect is registered on the endpoint. So the spread is added after Equalizer APO: suspect
  the C-Media driver's own DSP (panel `C:\WINDOWS\system\Cm106eye.exe`: environment/Xear/speaker shifter), possibly
  switched on when VPX first ran in mode 5 (DirectSound 3D). Next: owner checks the panel + reboots; then replay the
  voice check (clips are temporary: regenerate with Windows speech, 16-bit mono 48 kHz).
  **13:27 owner: switching "DSP Mode" ON in the C-Media panel (Main Setting) removed the echo** (screenshot: 8 CH,
  7.1 Speakers, 48 kHz, Shifter panel greyed). Not understood yet why ON is the clean state (CLAUDE.md said "no DSP
  effect"); voice check replayed 13:28, owner's answer on "one place each" still open. Flippers still heard front + back.
  13:35 owner: voices **still spread** over several speakers with DSP Mode ON (no echo). Driver settings (read-only,
  `HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e96c-...}\0011\Settings`): `VSpeakerPos` set, `ListenerMode = 1`,
  `GlobalReverb = 1C`, `ReverbLevel = 0`, `BassManagement = 0`, `FrontRearXchg = 0`, `SpeakerConfig = 7`. Suspect: DSP
  Mode ON = virtual speaker shifter mixes channels; DSP OFF + an Environment on the Effect tab = the echo. Wanted
  state: DSP Mode OFF and Environment none (as in the morning, when voices were clean). Fallback: Windows' own driver.
  13:41–13:50: Effect tab shows Environment "Generic", no picture button pressed (the list has no "none"); both DSP
  buttons (Virtual Speaker Shifter, Xear) unlit. Owner unticked Center + Subwoofer in the Windows speaker setup; echo
  is gone and the backbox is clean, but a voice on one exciter channel is still heard on the front AND rear pair of
  that side (voice checks 13:41, 13:48, 13:49). DSP Mode on/off during these runs: not confirmed by the owner.
  Loopback stays clean, so it is the driver or the cabinet. Plan: reboot with DSP Mode off; if still mixed, pull the
  Side plug and replay (cabinet vs driver), then consider Windows' own driver (usbaudio.sys; clean on 2026-11-10).
  **13:52 reboot with DSP Mode off: CabSound started with Windows (clean log); voice check 13:53: owner "I think one
  place each".** VPX had written `Sound3D = 4` again at 13:46 (third time; what writes it is still unknown, owner
  asked not to open Audio Options); set to 5 at 13:55, backup `App\backups\VPinballX.ini.20261111-135512.bak`.
  Open: owner flips in a table (expect flippers at the front exciters); check after VPX closes that the file stays 5.
  **Measured 13:59 (mode 5 stuck, swap OFF, DSP off, 21 flips, `listen`):** one flipper = front-right exciter −3 dBFS,
  rear-right −14, nothing left; the other = front-left −3, front-right −10, rear only background. So the signal now
  goes to the front exciters as intended; the owner still hears it "from all exciters". Remaining suspects: the
  cabinet carrying a −3 dBFS thump, or the driver after the loopback point. Click test (`clicks`, one exciter at a
  time: 1 click front-left, 2 front-right, 3 rear-left, 4 rear-right) played 14:00; owner's answer open.
  **14:10 single-exciter tests (Probe `voice` with generated clips, one side at a time, front then rear):**
  flipper-like thump (150 Hz + clack) = front and rear heard together; sharp clack without lows = **clearly front vs
  rear**; voice = not clearly separate. So the spread depends on frequency: routing and driver are right, and the
  low/mid part of a sound travels through the cabinet (all exciters on one cabinet; the amp also builds sub + shaker
  from the exciter inputs). **Conclusion: flipper routing is solved (swap OFF, mode 5, DSP off); what remains is
  physical.** Remedies are taste: amp shaker/sub knobs, exciter low cut per table (e.g. 120 Hz), exciter levels.
  **DONE 14:12 (published, NOT committed): CabSound's Front exciters = RL RR, Rear exciters = SL SR**
  (`EqApoFile.Build`, `TestTone.ChannelsFor`; 388 tests). No data change needed: the saved Front/Rear numbers were
  always tuned on the same physical exciters (PinVol era and swap-ON era both put "Front" on the exciters near the
  player). `CabSound.txt` now has `Channel: RL RR` (front) before `Channel: SL SR` (rear); backup of the old file and
  exe: `App\backups\*.20261111-141238.bak`. **Owner confirmed 2026-11-11: "Front exciters down" quietens the pair near him.**
  Voice check for this layout: front voices on ch 4 5, rear on ch 6 7. Still uncommitted as well: Probe `listen` mode
  (`tools/CabSound.Probe/ListenTest.cs`), CLAUDE.md and this file.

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
- **Owner walkthrough 2026-11-11 (build 8a1bffd), confirmed so far:**
  - Part 1 (menu in Popper): done, see items 8 and 10.
  - Part 2 (pop-up in a table: same place and size, "Magna + Vol Up: full menu" line, level text readable): OK.
  - Part 3 (menu in a table: opens and pauses, also with a flipper held; 10 rows fit; flippers move, magnas change
    with sound, nothing reaches the table; Reset needs two presses; Start closes and resumes, no lag or stuck key): OK.
  - Part 4 (Vol Up closes, 15 s idle closes and resumes, Esc while open, overlapping flippers in a table never
    scroll on their own, first flipper press in the game after an idle close works): OK.
  - Part 5 (low cut per table from the menu, sound on 2–3 tables, Gentle on the Sound tab): owner says it all works;
    not yet asked back: any click on a level change, any exciter rattle on Gentle, and which low cut he keeps.
  - Still open: Part 6 (Display page and Display tab), Part 7 (restart keeps settings, reboot).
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
- 2026-12-11: Jaws ring effects had no area (AT0 AL0 AH100 AW100) unlike every working row; rings stayed dark while sides worked. Added the area in `C:\DirectOutput\dof-flasher-fix.ps1` (backups in `C:\DirectOutput\backups`, `*before-area.bak`). Owner to check the rings on Jaws.
- 2026-12-11: DOF scan of all 10.9 tables. `dof-flasher-fix.ps1` now also copies config rows for tables 10.9 names differently: Harry Potter, Stranger Things, Munsters (table-ID rom names) and John Wick (`john_wick_legend`). Backups `C:\DirectOutput\backups\*before-alias.bak`. Still no row: America's Most Haunted, Fireworks Mania, Revenge From Mars (rfm_260). Owner to check the four tables' LEDs.
- 2026-12-11: script scan of all 98 10.9 sidecars (all compile). Fixed (backups `App\backups\*.vbs.20261211-163528.bak`): flipper helpers (Distance, DistancePL, Radians, DistanceFromFlipperAngle) added to Beachboys, Borderlands, John Wick; drain/popper sound played before AddBall in Pirates and Elvira (ActiveBall was gone, E_POINTER). Not checked: tables with embedded scripts (Revenge From Mars, Tales of the Arabian Nights). Stranger Things PUP screen 2 missing (not script).
