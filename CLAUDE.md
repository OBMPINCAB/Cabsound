# CabSound — handoff for Claude Code

CabSound replaces PinVol (per-table volume/SSF levels) and adds an Equalizer APO front end
for this virtual pinball cabinet. **Read PLAN.md first** — it is the approved plan and lists
what is done, what was confirmed on the cabinet, and the build order. Then read HANDOFF.md
for where the last session stopped.

## How the owner wants to work (always follow)
- Concise answers, bullets, no fluff. Simple over clever; readable, maintainable code.
- **TDD always**: write/adjust tests before implementation. Small, testable increments.
- Ask, don't assume, when uncertain. Match the existing code style and patterns.
- Never change the owner's live files (Equalizer APO config.txt, PinVol files, VPX/Popper
  settings) without a backup and the owner's OK.

## Build / test
- `.NET 10 SDK`. Run `dotnet test tests\CabSound.Core.Tests` (or `run-tests.bat`).
  Last result: 873 passed, 0 failed (2026-12-01, with the launcher tick).
- Launcher tick (2026-12-01): tick on flipper/magna presses in VPX 10.9's launcher (`LauncherTick`, `TickPresses`,
  `TickPlayer`; Sound tab). Published 2026-12-09, not committed: HANDOFF.md.
- `table-check.bat scan | check | stereo | unmono | backglass | table | restore` = table sound/SSF scanner + safe sound patches
  (`table` = backbox sounds back to Table output, for impact effects: the backbox does not drive sub/shaker)
  (see HANDOFF.md). Stereo is fine for SSF (measured 2026-11-14); `unmono` undoes the old mono step per table.
  Loop in **batches of 5 tables** (one plan, one owner's OK per batch; 2026-11-14): skill `.claude/skills/table-sound-fix`,
  log `docs/tables-sound-log.md`. Table loop complete 2026-11-14 (stereo back on 79 tables, sidecar fixes; HANDOFF.md
  "Start here"); open: Mass Effect (owner), the owner's ear on the cabinet. Batman 66 heard: good.
- `run-probe.bat` = tests + build + Probe (cabinet test tool, logs to probe-log.txt).

## Layout
- `src/CabSound.Core` — pure logic, fully unit-tested (PinVol import, table keys, levels,
  presets (six, linked: PresetLevels = preset + table adjustment), CabSound.txt builder (low cuts, levels with headroom, jack swap), config.txt reader + take-over, bindings/gestures, conflict
  checker, ButtonTwins, control layouts, overlay menu state, menu keys, calibration: BandNoise, CalibrationMath,
  CalibrationWizard and ExciterLimitCheck (state machines), engine calibration mode).
- `src/CabSound.Platform` — Windows-only: TableWatcher (WMI), JoystickReader (winmm),
  KeyboardWatcher (LL hook, optional HoldBack), SystemVolume (NAudio), KeySender,
  PopperControls (winsqlite3, read-only), NoisePlayer (plays a sample source on the card, WASAPI shared).
- `tools/CabSound.TableCheck` — table sound scanner (OpenMcdf 2.4.1 for .vpx I/O; logic in Core: VpxSound, VpxGameData,
  TableSoundCheck, TableSoundReport, VpxPatchCheck). `scan` changes nothing; `mono` backs up to App\backups first.
- `tools/CabSound.Probe` — console test tool with a WinForms test overlay (`voice`, `listen`, `tone`, `noise`, `word` modes).
- `src/CabSound.App` — WPF tray app (built-in Fluent theme): PinVol keys, pop-up, and the CabSound window
  (Now Playing / Tables / Presets / Calibration / Sound / Display). Steps A–E done (see PLAN.md); step F (on-screen menu + display settings) code done + reviewed on branch step-f/menu, awaiting cabinet checks (see HANDOFF.md). Presets built 2026-11-11. Calibration wizard + exciter limit check built 2026-11-12 (Calibration tab; cabinet checks open: HANDOFF.md "Start here"). Menu "Save / reset" page built 2026-11-12. All published 2026-11-12 12:24. Volume mixer check published 15:24. Speaker check ("Check the speakers…", Sound tab) built 2026-11-12, published 16:09; then reworked to the owner's pace (named speaker, Next) and the three cabinet
  windows made turnable (Rotate, own bar), built 2026-11-12 evening, published 20:13 (HANDOFF.md). Next: the owner's cabinet checks; then the troubleshooting screen spec; step G after that.

## Cabinet facts (verified)
- **Owner's choice, latest 2026-11-12 (supersedes the earlier same-day choice of 4): VPX `Sound3D = 5`**
  ("7.1 Surround Sound Feedback (enhanced)"). Earlier on 2026-11-12 the owner had picked 4 ("front is rear") because
  it sounded best; they then asked for 5 again. Do not change it without asking. Jack swap stays OFF.
- PC: C:\vPinball (VisualPinball, PinUPSystem, FuturePinball). VPX settings:
  %APPDATA%\VPinballX\VPinballX.ini. Popper DB: C:\vPinball\PinUPSystem\PUPDatabase.db.
- PinVol: C:\Users\PINBALL\Desktop\PinVol-20251008 (171 table rows; most at BG -10 / +10 / +10).
- Equalizer APO: C:\Program Files\EqualizerAPO\config\config.txt (Include: PinVolSSF.txt).
- Audio: USB 7.1 card → Cleveland Software Design SSF amp. C/SUB jack NOT connected: amp makes
  sub + shaker from its inputs (own knobs); backbox (L R) sounds do NOT drive sub/shaker (owner, 2026-11-14). VPX audio: `Sound3D = 5` ("7.1 Surround Sound
  Feedback (enhanced)"), set 2026-11-10; the old 4 ("front is rear") put flippers on the rear exciters.
  Found back on 4 on 2026-11-11 12:28 (cause unknown; VPX rewrites the file when it closes); set to 5 again, backup
  App\backups\VPinballX.ini.20261111-123219.bak. VPinballX.ini is ANSI, not UTF-8: edit it byte-safe (Latin-1), VPX closed.
  **Confirmed per channel (voice check 2026-11-10):** L R = backbox; SL / SR = front-left /
  front-right exciters (near player); RL / RR = rear-left / rear-right (near backbox). The rear
  pair was L/R swapped in the wiring; owner fixed it. **2026-11-10 later:** a Windows update
  (usbaudio.sys 10.0.26100.9974) swapped the Side and Rear jacks; fixed with
  `Copy: SL=RL SR=RR RL=SL RR=SR` after the Include line in config.txt (backup:
  App\backups\config.txt.20261110-182640-before-swap.bak). If a future update undoes the
  driver change, remove that line. Owner confirmed with the voice check. **From the 2026-11-11 build on,
  the swap is the "Side and Rear jacks swapped" setting on the Sound tab (CabSound writes the Copy line
  last in CabSound.txt); "Back to PinVol" is gone, the pre-take-over config.txt is kept in App\backups.**
  **2026-11-11 08:22: C-Media vendor driver (`USBMULCD` 10.0.8.2167, panel `Cm106eye.exe`) replaced usbaudio.sys.**
  Card is now "Speakers (USB Multi-Channel Audio Device)", new endpoint ID; Equalizer APO active on it. Panel must stay:
  8 CH, 7.1 Speakers, 48 kHz, DSP Mode OFF (Virtual Speaker Shifter / Xear off); Windows speaker setup: Center and
  Subwoofer unticked. A wrong panel state gave echo and channels spread over all speakers (2026-11-11 afternoon);
  fixed by DSP off + reboot.
  **CORRECTED 2026-11-11 afternoon (supersedes the SL/SR = front lines above):** VPX sends player-end sounds
  (flippers) to the Rear channels RL RR (SSF standard; measured with the Probe `listen` mode). With this driver the
  **jack swap must be OFF**: then RL RR = front exciters (near player), SL SR = rear exciters (near backbox); owner
  confirmed with the voice check (front voices on ch 4 5, rear on ch 6 7). The morning check passed with the swap ON
  only because its labels assumed SL SR = front. CabSound follows this since the 14:12 build: Front exciters =
  RL RR, Rear exciters = SL SR (`EqApoFile.Build`, `TestTone.ChannelsFor`). The flipper's sharp clack is at the front;
  its thump and voices are heard at both ends because low/mid frequencies travel through the cabinet (single-exciter
  tests: clacks clearly front vs rear, thumps not). That part is physical, not routing.
  Tones/chimes by ear were unreliable (the playfield rings); use the Probe `voice` check for channel tests and
  `listen` (per-channel loopback levels after Equalizer APO) to see what a program sends.
  **Windows "Audio enhancements" must stay ON for the card** (Settings → System → Sound → the card). Off = Equalizer
  APO bypassed: levels and low cuts do nothing, table volume still works (found 2026-11-12; registry
  `...\MMDevices\Audio\Render\{endpoint}\FxProperties`, value `{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},5` = 1 means off).
- PinOne = joystick 0; every button sends key + joystick button (e.g. L flipper = LShift + btn 4).
  Popper JoyCodes are 0-based. PinVol-only buttons: btn 20/21 VolUp/Down, 19/16 F4/F5,
  17/18 Ctrl+I/Ctrl+G. btn 24 unknown/free.
- Holding back flipper/magna/Start keys from VPX via the LL hook works; VPX pause key P works;
  topmost overlay shows over the playfield. Overlay needs user-set rotation (default unclear).
