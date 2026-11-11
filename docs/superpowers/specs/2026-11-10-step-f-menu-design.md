# Step F — on-screen cabinet menu + display settings

Status: **spec, owner answers in (2026-11-10); awaiting owner review.** Builds on PLAN.md "Controls",
"Quick pop-up", "On-screen display settings" and steps D/E (tray app, PinVol keys, engine thread, window).

## Goal
Change levels and display settings from the cabinet, without a keyboard or the PC screen: a menu on the
playfield driven by flippers / magna saves / Start while the table is paused. Plus proper placement
settings for the pop-up and the menu (rotation, position, size, opacity, monitor).

## Done when
- Magna + Vol Up opens the menu; a VPX table pauses; flippers move, magnas change, Start closes; the
  table resumes. Flippers/magna/Start never reach VPX while the menu is open; no stuck magna afterwards.
- Every menu item changes the sound (or display) at once and is kept/saved like a button press.
- Pop-up and menu each have their own placement, editable from the cabinet menu and from a new
  **Display** tab in the CabSound window, with live preview.
- After the update the pop-up is exactly where it is today (PinVol's imported box).

## Not in F
Rebinding keys / Controls screen (G), joystick input, Sub row (jack not connected; stays hidden),
Settings screen, wizard (H), Sound Setup (I).

## Owner decisions (2026-11-10)
1. **Trigger:** Magna + Vol Up (PinOne sends Ctrl+VolumeUp). Vol Up alone stays on-press with repeat.
2. **Keys in menu:** menu keys only; all PinVol keys/combos are ignored while it is open, except
   Vol Up (alone) = close. (Magna + Vol Up can't close it: the magna press is already "less".)
3. **Items:** Table volume, Backbox, Front exciters, Rear exciters, Global/Night volume, Night mode,
   Reset table, Display.
4. **Changes are always kept** (heard live, auto-saved like buttons). Start, Vol Up or 15 s idle just close.
   No restore, so the menu drives the engine directly; `OverlayMenu` keeps no copy of the levels.
5. **Display:** per window (pop-up, menu): monitor, rotation, position preset + nudge, size, opacity.

## Menu behaviour
- **Open:** `OpenMenu` = Ctrl + VolumeUp combo (either Ctrl) in `ControlLayouts.PinVolKeys`; fires once,
  no repeat. Opens any time (also in Popper / no table).
- **Pause:** only for VPX tables (table key starts with `VP.`). CabSound taps VPX's Pause key (from
  `MenuKeys`, read from `VPinballX.ini`) once **no Ctrl is down** (so VPX sees P, not Ctrl+P); usually
  the moment the magna is released. On close it taps Pause again (only if it paused).
- **Close:** Start, Vol Up (alone), 15 s without menu input, or the table changes. Close = hide window,
  resume (if paused), normal key handling again.
- **Navigation:** left flipper = up, right flipper = down (wraps). Left magna = less, right magna = more.
  Flippers and magnas repeat when held (same timing as the buttons: 0.4 s, then every 0.1 s).
- **Hold back from VPX/Popper:** flippers, magnas, Start (`MenuKeys`) — only key-downs that happen while
  the menu is open, and the key-up of those same presses (also if the menu closed in between). A key that
  was already down when the menu opened (the magna used to open it) gets its key-up passed on, so VPX
  never sees a stuck key. Exit and all other keys pass through. Vol keys stay held back from Windows
  (as today). Keys CabSound sends itself (Pause) always pass.
- **No pop-up** while the menu is open (the menu shows the values); pop-ups resume after closing.

### Main page
| Row | Shows | Less / more |
|---|---|---|
| Table volume | 0–100 | − / + volume step |
| Backbox | offset dB, orange at limit | −1 / +1 dB (limits -10 / +3, same as buttons) |
| Front exciters | offset dB | −1 / +1 dB |
| Rear exciters | offset dB | −1 / +1 dB |
| Global volume / Night volume (label follows night mode) | 0–100 | − / + volume step |
| Night mode | On / Off | left = off, right = on |
| Reset table | "System volume, 0 dB" | first press: "Press again to reset"; second press within 3 s: reset (same as the window's Reset). Moving away cancels. |
| Display › | | either magna opens the Display page |

Header: table name. Footer hint: "Flippers: move · Magna: change · Start: close".

### Display page
| Row | Values |
|---|---|
| Window | Pop-up / Menu (which placement the rows below edit) |
| Rotation | 0 / 90 / 180 / 270 |
| Position | Lockdown bar / Middle / Backbox |
| Nudge along | px, steps of 10 (along the lockdown bar) |
| Nudge toward backbox | px, steps of 10 |
| Size | 50–200 %, steps of 10 % (both sides) |
| Opacity | background 30–100 %, steps of 10 % |
| Monitor | cycles through connected monitors |
| ‹ Back | either magna returns to the main page |

- Editing the **menu**'s placement moves the menu itself at once.
- Editing the **pop-up**'s placement shows a sample pop-up ("Sample", "Pop-up position") at its place,
  kept visible while the Display page is open with Window = Pop-up.

## Display model
- **Rotation** says where the "up" of the text points: 0 = screen top, 90 = right, 180 = bottom,
  270 = left. That edge is the **backbox**; the opposite edge is the **lockdown bar**.
  (Today's pop-up: 270 → backbox left, lockdown bar right; PinVol's box at x 3610 is at the lockdown bar.)
- **Placement** (one for pop-up, one for menu):
  `OverlayPlacement(string? Monitor, int Rotation, OverlayPosition Position, int Along, int Toward, int Width, int Height, int SizePercent, int OpacityPercent)`
  - `Monitor` = Windows device name (`\\.\DISPLAY3`); missing/unknown → primary monitor.
  - `Width`/`Height` = the unrotated base box in pixels (as the text reads); drawn size =
    base × `SizePercent` / 100 (Size % starts at 100 for the migrated pop-up and both defaults).
  - `Position`: Lockdown bar = box touches the lockdown edge; Backbox = touches the backbox edge;
    Middle = centred. Always centred along the bar. Then `Toward` moves it toward the backbox, `Along`
    along the bar (positive = to the player's right).
  - Result kept inside the monitor.
- `OverlayLayout.Place(placement, monitorBounds) → pixel rect` (Core, pure, tested for all 4 rotations
  and 3 presets).
- **Defaults:** pop-up 400×120, Lockdown bar, opacity 80 %; menu 900×700, Middle, opacity 85 %;
  both on the pop-up's monitor and rotation.
- **Data:** `CabSoundData.Overlays = OverlaySettings(OverlayPlacement Popup, OverlayPlacement Menu)`, new
  and optional. The old `Display` (pixel box) stays in the file untouched.
- **Migration (once, at startup, App passes the monitor list):** if `Overlays` is missing and `Display`
  exists, convert the box to monitor (the one containing it) + rotation + Lockdown bar + the nudge that
  gives exactly the same pixel rect; size = the box. Then saved. With no `Display`, defaults.
  Today's box (3610, 50, 180×2035, 270°) → DISPLAY3, Lockdown bar, Toward +50, Along +12 (centre y = (2160−2035)/2 = 62, integer), 2035×180.

## Architecture
- **Engine thread stays the only writer.** Menu changes are queued engine calls (`Workers.Run`), like
  the window's.
- **Core (TDD):**
  - `OverlayMenu` rewritten: navigation only — pages, rows, selected row, reset confirm, 15 s idle,
    Display "Window" choice. `Handle(MenuCommand, now)` returns an effect (`Adjust(row, ±1)`,
    `Reset`, `SetDisplay(...)`, `Close`, none); the old level copy and ±limit clamp go.
  - `MenuSession`: input while the menu is open — which keys to hold back (down/up pairing), when to tap
    Pause (no Ctrl down), repeat for flippers/magnas, Start / Vol Up = close. Pure, given key events + time.
  - `OverlayLayout`, `OverlayPlacement`, `OverlaySettings`, migration.
  - `CabSoundEngine`: `MenuAdjust(row, dir, now)` (same as the keys, no pop-up), reset via existing
    `Reset`, `SetOverlay(which, placement, now)`; `EngineState` gets `Overlays`.
  - `ControlLayouts.PinVolKeys`: `OpenMenu` = Ctrl + VolumeUp combo; `ButtonPresses` doesn't repeat it.
- **App:**
  - `MenuWindow`: no-focus, topmost, click-through (same pattern as `Popup`); shows `OverlayMenu` +
    `EngineState`; content in a Viewbox, rotated; placed with `OverlayLayout`.
  - `Popup` uses `OverlayLayout` + opacity; sample mode for the Display page.
  - `Workers` input loop: normal mode (PinVol keys) / menu mode (`MenuSession`). The hook's `HoldBack`
    asks `MenuSession` (a quick lookup, no file/UI work on the hook thread).
  - **Display** tab in the CabSound window: Pop-up / Menu, same fields, "Preview" (shows that window on
    the cabinet screen ~5 s).
- Platform: `KeyboardWatcher.HoldBack` gets the key's down/up and the `Key` event reports whether the
  key was held back (needed to pair key-ups with held-back key-downs). `KeySender.Tap` as is.
- Probe's old menu test is removed (it used the old `OverlayMenu`; the App replaces it).

## Build order
1. Display model + `OverlayLayout` + migration; pop-up placed by it (cabinet: pop-up unchanged).
2. Menu Core: `OverlayMenu`, `MenuSession`, engine methods, `OpenMenu` binding.
3. `MenuWindow` + `Workers` menu mode (cabinet: open/pause/hold back/close).
4. Display page in the menu + Display tab in the window.

## Testing
- Core: unit tests first for every piece (layout per rotation/preset/nudge/clamp, migration round-trip of
  today's box, menu navigation/effects/reset confirm/timeout, session hold-back pairing incl. key already
  down at open, pause after Ctrl release, close keys, engine menu methods, old JSON still loads).
- `run-tests.bat` → Failed: 0 at each step.

## Cabinet checks
- Pop-up in the same place after the update.
- Magna + Vol Up opens the menu over a running table; table pauses; Start closes and it resumes.
- While open: flippers/magna/Start do nothing in VPX; after close no stuck magna; no input lag.
- Each row changes the sound; reset works; Vol Up and 15 s idle close.
- Display page: rotation/position/size/opacity/monitor move the windows live; saved after restart.
- Risk to check first: VPX pauses on the injected P (Probe proved it, but with Ctrl released).

## Files
Only `CabSound.json` and `CabSoundSSF.txt` are written (as today). Nothing touches VPX, Popper or
Equalizer APO files.
