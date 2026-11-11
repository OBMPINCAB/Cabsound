# Step F — On-screen Menu + Display Settings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A cabinet menu on the playfield (Magna + Vol Up; flippers move, magnas change, Start closes; table paused) plus per-window placement settings for the pop-up and the menu.

**Architecture:** Core gets pure, tested pieces: overlay placement model + layout math + migration, a navigation-only `OverlayMenu`, `OverlayEditor` (display rows), `MenuHoldBack` (hook-thread key hold-back), `MenuSession` (menu-mode input), and engine methods that apply menu effects without a pop-up. The App adds `MenuWindow`, a menu mode in `Workers`' input loop, placement for `Popup`, and a Display tab. The engine thread stays the only writer.

**Tech Stack:** .NET 10, C#, xUnit (`tests/CabSound.Core.Tests`), WPF (App), Win32 LL keyboard hook (Platform).

**Spec:** `docs/superpowers/specs/2026-11-10-step-f-menu-design.md`

## Global Constraints
- TDD in Core: test first, see it fail, then code. `dotnet test tests\CabSound.Core.Tests` → `Failed: 0` after every task.
- Engine thread is the only writer of engine state (`Workers.Run` / queued actions).
- Hook thread does no file/UI work; hold-back decisions are a quick lookup under a lock.
- Pop-up and menu windows never take focus: `WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW`, shown without activating, placed in pixels with `SetWindowPos`.
- Level limits = the buttons' limits: SSF -`SsfLimitDb` / +`SsfBoostLimitDb` (now -10 / +3), volume 0–100 in `VolumeStep` steps.
- Only `CabSound.json` and `CabSoundSSF.txt` are written. Never touch VPX, Popper or Equalizer APO files.
- Menu idle timeout 15 s; reset confirm window 3 s; repeat 400 ms then every 100 ms.
- Display steps: nudge 10 px, size 50–200 % in 10 % steps, opacity 30–100 % in 10 % steps.
- Defaults: pop-up 400×120, Lockdown bar, opacity 80 %; menu 900×700, Middle, opacity 85 %; size 100 %.
- Match existing style: records, file-scoped namespaces, short XML summaries, plain-English names.

## Review Focus
1. **Key already down when the menu opens** (the magna used to open it, keyboard auto-repeat): its repeats and key-up must pass to VPX and must not become menu commands; no stuck magna. → Task 7 tests `KeyDownBeforeOpen_RepeatsAndUpPass`, Task 8 `RepeatOfOpeningKeys_IsIgnored`.
2. **Menu closes while a held-back key is still down** (Start pressed to close): its key-up must still be held back, or VPX sees an up without a down / starts a game. → Task 7 `HeldKey_UpAfterClose_StillHeldBack`.
3. **Vol Up held from the opening combo** must not close the menu by auto-repeat. → Task 8 `RepeatOfOpeningKeys_IsIgnored`.
4. **Table exits/changes while the menu is open** (Exit key passes through): menu closes and does not tap Pause on a table that is gone. → Task 8 `Close_WithoutPause_WhenTableGone`.
5. **Monitor saved in the file is no longer connected** (or old file without `Overlays`): falls back to primary, nothing off-screen. → Task 3 `UnknownMonitor_UsesPrimary`, `Place_ClampsInsideMonitor`.

---

### Task 1: Make `RepeatTimer` generic

**Files:**
- Modify: `src/CabSound.Core/RepeatTimer.cs`, `src/CabSound.Core/ButtonPresses.cs`
- Test: `tests/CabSound.Core.Tests/RepeatTimerTests.cs`

**Interfaces:**
- Produces: `RepeatTimer<T>(int firstDelayMs = 400, int intervalMs = 100) where T : notnull` with `Start(T, long)`, `Stop(T)`, `IReadOnlyList<T> Tick(long)`. `ButtonPresses` takes `RepeatTimer<CabAction>?`.

- [ ] **Step 1:** Change `RepeatTimerTests` to use `RepeatTimer<CabAction>`; add `Fact WorksWithAnyKey`: `var r = new RepeatTimer<int>(); r.Start(7, 0); Assert.Empty(r.Tick(399)); Assert.Equal([7], r.Tick(400));`
- [ ] **Step 2:** Run `dotnet test tests\CabSound.Core.Tests --filter RepeatTimer` → build FAIL.
- [ ] **Step 3:** Make the class generic; update `ButtonPresses`.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `refactor: generic RepeatTimer`.

### Task 2: Overlay placement model in `CabSoundData`

**Files:**
- Create: `src/CabSound.Core/OverlaySettings.cs`
- Modify: `src/CabSound.Core/CabSoundDataFile.cs` (add `Overlays`)
- Test: `tests/CabSound.Core.Tests/CabSoundDataFileTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record MonitorInfo(string Name, int X, int Y, int Width, int Height, bool Primary);`
  - `[JsonConverter(typeof(JsonStringEnumConverter<OverlayPosition>))] public enum OverlayPosition { LockdownBar, Middle, Backbox }`
  - `public enum OverlayKind { Popup, Menu }`
  - `public sealed record OverlayPlacement(string? Monitor, int Rotation, OverlayPosition Position, int Along, int Toward, int Width, int Height, int SizePercent = 100, int OpacityPercent = 80);` — Width/Height = unrotated base box in px; drawn size = base × SizePercent / 100.
  - `public sealed record OverlaySettings(OverlayPlacement Popup, OverlayPlacement Menu) { public OverlayPlacement Get(OverlayKind k); public OverlaySettings With(OverlayKind k, OverlayPlacement p); }`
  - `CabSoundData.Overlays` (`OverlaySettings?`, default null, added as the last parameter). `Display` stays.

- [ ] **Step 1:** Tests: `Overlays_RoundTrip` (save/load a data with both placements, `Position` written as `"LockdownBar"` in the JSON text); `OldFile_WithoutOverlays_LoadsNull` (existing step-D JSON fixture → `Overlays == null`, `Display` kept); `OverlaySettings_GetWith` (With(Menu, p).Get(Menu) == p, Popup unchanged).
- [ ] **Step 2:** Run → FAIL (types missing).
- [ ] **Step 3:** Add the types and property.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `feat: overlay placement settings`.

### Task 3: `OverlayLayout` — placement → pixels, migration, defaults

**Files:**
- Create: `src/CabSound.Core/OverlayLayout.cs`
- Test: `tests/CabSound.Core.Tests/OverlayLayoutTests.cs`

**Interfaces:**
- Consumes: Task 2 types.
- Produces (static class `OverlayLayout`):
  - `public readonly record struct PixelRect(int X, int Y, int Width, int Height);`
  - `PixelRect Place(OverlayPlacement p, IReadOnlyList<MonitorInfo> monitors)`
  - `MonitorInfo FindMonitor(string? name, IReadOnlyList<MonitorInfo> monitors)` — by name, else primary, else first; empty list → stand-in `("", 0, 0, 1920, 1080, true)`.
  - `OverlaySettings FromPinVolBox(DisplaySettings box, IReadOnlyList<MonitorInfo> monitors)` — migration.
  - `OverlaySettings Defaults(IReadOnlyList<MonitorInfo> monitors)` — no PinVol box.
  - `OverlaySettings Resolve(CabSoundData data, IReadOnlyList<MonitorInfo> monitors)` — `Overlays` ?? (`Display` is not null ? FromPinVolBox : Defaults).

Algorithm for `Place` (spec "Display model"):
```
w = round(Width*Size/100), h = round(Height*Size/100); rotation 90/270 → (sw, sh) = (h, w) else (w, h)
up u: 0→(0,-1) 90→(1,0) 180→(0,1) 270→(-1,0);  player's right r = (-u.y, u.x)
x = M.X + (M.W - sw)/2, y = M.Y + (M.H - sh)/2            (integer division: centred)
LockdownBar: move to the edge opposite u (u.x=-1 → x = M.X+M.W-sw; u.x=1 → x = M.X; same for y)
Backbox:     move to the edge u points to
x += Toward*u.x + Along*r.x;  y += Toward*u.y + Along*r.y;  clamp so the box stays on the monitor
```
`FromPinVolBox`: monitor = one containing the box centre (else primary); rotation from the box; Width/Height = box size un-rotated (90/270 swap); LockdownBar; Toward/Along = dot(boxPos − basePos, u / r) so `Place` returns exactly the box. Popup opacity 80. Menu = same monitor + rotation, Middle, 900×700, 0/0, opacity 85.

Monitors in tests: `Play = new("\\\\.\\DISPLAY3", 0, 0, 3840, 2160, true)`, `Back = new("\\\\.\\DISPLAY1", 3840, 0, 2560, 1440, false)`.

- [ ] **Step 1:** Tests (`Theory` where natural):
  - `Middle_Rotation0_Centred`: 400×120 → `(1720, 1020, 400, 120)`.
  - `LockdownBar_PerRotation`: 400×120 on Play → 0: `(1720, 2040, 400, 120)`; 90: `(0, 880, 120, 400)`; 180: `(1720, 0, 400, 120)`; 270: `(3720, 880, 120, 400)`.
  - `NoMonitors_UsesStandIn`: empty list → `FindMonitor` returns `("", 0, 0, 1920, 1080, true)`.
  - `Backbox_Rotation270_LeftEdge`: `(0, 880, 120, 400)`.
  - `Toward_And_Along_Rotation270`: Toward 50, Along 12 → x − 50, y − 12.
  - `Size150_ScalesBothSides`: 400×120 at 150 % → 600×180.
  - `Place_ClampsInsideMonitor`: Toward 99999 → box stays within Play.
  - `OnSecondMonitor_UsesItsBounds`: Monitor = Back name, Middle → `(3840 + 1080, 660, 400, 120)`.
  - `UnknownMonitor_UsesPrimary`: name `"\\\\.\\DISPLAY9"` → same as Play.
  - `FromPinVolBox_TodaysBox_PlacesExactly`: `new DisplaySettings(3610, 50, 180, 2035, 270)` → Popup = `(DISPLAY3, 270, LockdownBar, Along 12, Toward 50, 2035, 180, 100, 80)` and `Place` → `(3610, 50, 180, 2035)`; Menu = `(DISPLAY3, 270, Middle, 0, 0, 900, 700, 100, 85)`.
  - `Resolve_PrefersOverlays_ThenDisplay_ThenDefaults`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement `OverlayLayout`.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `feat: overlay layout and PinVol box migration`.

### Task 4: Engine owns overlay settings

**Files:**
- Modify: `src/CabSound.Core/CabSoundEngine.cs`, `src/CabSound.Core/EngineState.cs`
- Test: `tests/CabSound.Core.Tests/CabSoundEngineWindowTests.cs`

**Interfaces:**
- Consumes: Task 2/3.
- Produces: `void SetOverlay(OverlayKind kind, OverlayPlacement p, long nowMs)` (no-op when equal; else data saved via `_writes.DataChanged`); `EngineState.Overlays` (`OverlaySettings`, last parameter) = `data.Overlays ?? OverlayLayout.Defaults([])`. (The App resolves `Overlays` before creating the engine, Task 5; the fallback only keeps tests and odd files safe.)

- [ ] **Step 1:** Tests: `SetOverlay_Saves_AndShowsInState` (set Menu placement → `State.Overlays.Menu` equal, `SaveData` called after the 2 s data delay with `Overlays.Menu` equal); `SetOverlay_Same_DoesNothing` (no save).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** All tests PASS.
- [ ] **Step 5:** Commit `feat: engine stores overlay placements`.

### Task 5: App — monitors, migration at startup, pop-up placed by layout

**Files:**
- Create: `src/CabSound.App/Monitors.cs`
- Modify: `src/CabSound.App/StartupFlow.cs`, `src/CabSound.App/Popup.cs`, `src/CabSound.App/CabSoundApp.cs`, `src/CabSound.App/EngineOutput.cs`

**Interfaces:**
- Consumes: `OverlayLayout.Resolve`, `Place`; `EngineState.Overlays`.
- Produces: `static IReadOnlyList<MonitorInfo> Monitors.All()` (from `Forms.Screen.AllScreens`, pixels); `Popup(OverlayPlacement placement)`; `Popup.Place(OverlayPlacement p)` (re-applies rotation, opacity, rect on next show); `Popup.ShowSample(bool on)` (Task 12 uses it).

- [ ] **Step 1:** `StartupFlow`: after loading/importing data, `data = data with { Overlays = OverlayLayout.Resolve(data, Monitors.All()) }`; if it was null before, save once (normal `CabSoundDataFile.Save`).
- [ ] **Step 2:** `Popup`: take `OverlayPlacement`; content wrapped in a `Viewbox` (base size drives the font layout at 100 %); background alpha = Opacity% of 255; `SetWindowPos` with `OverlayLayout.Place(p, Monitors.All())`. `CabSoundApp` creates it from `data.Overlays!.Popup` and calls `popup.Place(s.Overlays.Popup)` on `StateChanged` (UI thread).
- [ ] **Step 3:** Build: `dotnet build src\CabSound.App` → 0 errors; run all Core tests → PASS.
- [ ] **Step 4:** Commit `feat: pop-up placed by overlay layout; migrate PinVol box`.
- [ ] **Step 5 (owner, cabinet):** `publish-app.bat`, restart CabSound, press Vol Up in a table: pop-up in the same place and size as before; `CabSound.json` now has `Overlays`.

### Task 6: `OverlayMenu` rewritten as navigation only

**Files:**
- Modify: `src/CabSound.Core/OverlayMenu.cs` (replace), `src/CabSound.Core/MenuKeys.cs`, `tools/CabSound.Probe/Program.cs`
- Test: `tests/CabSound.Core.Tests/OverlayMenuTests.cs` (replace), `tests/CabSound.Core.Tests/MenuKeysTests.cs`

**Interfaces:**
- Produces:
  - `public enum MenuCommand { Up, Down, Decrease, Increase, Close }` (Start → `Close` in `MenuKeys.ToCommand`).
  - `public enum MenuPage { Main, Display }`
  - `public enum MenuRow { TableVolume, Backbox, FrontExciters, RearExciters, GlobalVolume, NightMode, Reset, Display, Window, Rotation, Position, NudgeAlong, NudgeToward, Size, Opacity, Monitor, Back }`
  - `public sealed record MenuEffect(MenuRow Row, int Direction, OverlayKind Window);`
  - `public sealed class OverlayMenu(long nowMs)`: `MenuPage Page`, `MenuRow Selected`, `OverlayKind EditingWindow` (starts `Popup`), `bool ResetArmed`, `bool IsClosed`, `static IReadOnlyList<MenuRow> Rows(MenuPage)` (Main: TableVolume…Display; Display: Window…Back, in enum order), `MenuEffect? Handle(MenuCommand c, long nowMs)`, `void Tick(long nowMs)`.
  - Old `MenuItem`, `MenuState`, `Level`, `NightMode`, `Save`/`Cancel` removed. Probe's menu test (lines ~74–160) is removed (the App replaces it); Probe keeps its other checks.

Rules: Up/Down move within the page and wrap; Decrease/Increase on value rows → `MenuEffect(row, -1/+1, EditingWindow)`; `Display` row (either magna) → Page Display, Selected Window; `Back` → Page Main, Selected Display; `Window` row → toggles `EditingWindow`, no effect; `Reset`: first press arms (`ResetArmed`), second press within 3000 ms → `MenuEffect(Reset, +1, …)` and disarms; moving or > 3 s disarms; `Close` or 15 000 ms idle (`Tick`) → `IsClosed`; after closed, `Handle` returns null.

- [ ] **Step 1:** Tests: `Opens_OnTableVolume_MainPage`; `Flippers_MoveAndWrap` (Up from TableVolume → Display); `Magnas_GiveEffects` (Increase on TableVolume → `(TableVolume, +1, Popup)`); `DisplayRow_OpensDisplayPage_BackReturns`; `WindowRow_TogglesEditingWindow_EffectsCarryIt` (toggle → Increase on Rotation → `(Rotation, +1, Menu)`); `Reset_NeedsTwoPresses_Within3s`; `Reset_Disarms_AfterMoveOrTimeout`; `Close_ClosesAndIgnoresLaterInput`; `Idle15s_Closes` (14 999 open, 15 000 closed); `MenuKeysTests`: Start (0x78) → `Close`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement; remove Probe menu test. **Step 4:** All tests PASS; `dotnet build tools\CabSound.Probe` OK.
- [ ] **Step 5:** Commit `feat: navigation-only OverlayMenu`.

### Task 7: `MenuHoldBack` + hook passes the decision

**Files:**
- Create: `src/CabSound.Core/MenuHoldBack.cs`
- Modify: `src/CabSound.Platform/KeyboardWatcher.cs`, `src/CabSound.App/Workers.cs` (signature only)
- Test: `tests/CabSound.Core.Tests/MenuHoldBackTests.cs`

**Interfaces:**
- Consumes: `MenuKeys.ShouldHoldBack(int vk)`.
- Produces:
  - `public sealed class MenuHoldBack(MenuKeys keys)` (thread-safe, one lock): `void SetActive(bool active)`; `bool Decide(int vk, bool down)` — called for every key on the hook thread.
  - `KeyboardWatcher.HoldBack` becomes `Func<int, bool, bool>?` (vk, down); event `Key` becomes `Action<int, bool, bool>` (vk, down, heldBack), raised after the decision. Injected keys: never held, `heldBack = false`.

Rules: tracks which menu keys are physically down. `SetActive(true)` marks keys down at that moment as *passing*. Down: passing → pass; active and menu key → hold, remember as held; else pass. Up: held → hold and forget; passing → pass and forget; else pass. `SetActive(false)` doesn't release held keys (their up is still held back).

- [ ] **Step 1:** Tests (LFlip 0xA0, LMagna 0xA2, Start 0x78): `Inactive_PassesAll`; `Active_HoldsMenuKeyDownAndUp`; `Active_PassesOtherKeys` (Esc 0x1B); `KeyDownBeforeOpen_RepeatsAndUpPass` (down 0xA2, SetActive(true), down 0xA2 → false, up 0xA2 → false); `HeldKey_UpAfterClose_StillHeldBack` (active, down Start → true, SetActive(false), up Start → true; next down Start → false).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement; update `KeyboardWatcher` and `Workers` (`HoldBack = (vk, _) => ControlLayouts.IsVolumeKey(vk)`, `Key += (vk, down, _) => …`) so the App still builds and behaves as today.
- [ ] **Step 4:** All tests PASS; `dotnet build src\CabSound.App` OK.
- [ ] **Step 5:** Commit `feat: MenuHoldBack; hook reports hold-back decision`.

### Task 8: `MenuSession` — menu-mode input

**Files:**
- Create: `src/CabSound.Core/MenuSession.cs`
- Test: `tests/CabSound.Core.Tests/MenuSessionTests.cs`

**Interfaces:**
- Consumes: `MenuKeys.ToCommand`, `RepeatTimer<MenuCommand>` (Task 1).
- Produces:
  - `public enum MenuSignalKind { Command, TapPause, Close }`, `public readonly record struct MenuSignal(MenuSignalKind Kind, MenuCommand Command = default)`.
  - `public sealed class MenuSession(MenuKeys keys, RepeatTimer<MenuCommand>? repeat = null)`: `bool IsOpen`; `IReadOnlyList<MenuSignal> Open(bool pauseTable, long nowMs)`; `IReadOnlyList<MenuSignal> Key(int vk, bool down, long nowMs)` (fed with **every** key, open or not, to track what is down); `IReadOnlyList<MenuSignal> Tick(long nowMs)`; `IReadOnlyList<MenuSignal> Close(bool tableStillRunning = true)`.

Rules: only a *new* press counts (key not already down; repeats and keys down at `Open` are ignored until released). Flippers/magnas → `Command`, repeating while held (400/100). Start (`Close` command) or VolumeUp 0xAF → `Close` signal (session closes itself; returns the resume `TapPause` too if it paused). `Open(pauseTable: true)`: `TapPause` as soon as neither Ctrl (0xA2/0xA3) is down — in `Open`'s result if none down, else on the Ctrl key-up. `Close`: `TapPause` only if it actually tapped one on open and `tableStillRunning`; a pending (unsent) pause is dropped.

- [ ] **Step 1:** Tests: `NotOpen_NoSignals`; `Open_CtrlDown_PausesOnCtrlUp`; `Open_NoCtrl_PausesAtOnce`; `Open_NoPause_ForNonVpx`; `Flipper_GivesCommand_AndRepeats` (0 → Up, 400 → Up, 500 → Up, after up none); `RepeatOfOpeningKeys_IsIgnored` (Ctrl+VolUp down before Open; repeated downs of 0xA2 and 0xAF → no signals; after their ups, a new 0xAF down → Close); `Start_Closes_AndResumes` (`[Close, TapPause]` when paused); `Close_WithoutPause_WhenTableGone`; `Close_BeforePauseSent_DropsPause`.
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** All PASS.
- [ ] **Step 5:** Commit `feat: MenuSession (menu-mode input, pause, close)`.

### Task 9: Engine applies menu effects; `OpenMenu` binding

**Files:**
- Create: `src/CabSound.Core/OverlayEditor.cs`
- Modify: `src/CabSound.Core/CabSoundEngine.cs`, `src/CabSound.Core/ControlLayouts.cs`, `src/CabSound.Core/ButtonPresses.cs`
- Test: `tests/CabSound.Core.Tests/CabSoundEngineMenuTests.cs`, `OverlayEditorTests.cs`, `ControlLayoutsTests.cs`, `ButtonPressesTests.cs`

**Interfaces:**
- Consumes: `MenuEffect`, `MenuRow`, `OverlayKind`, `MonitorInfo`, `SetOverlay`.
- Produces:
  - `static OverlayPlacement OverlayEditor.Step(OverlayPlacement p, MenuRow row, int dir, IReadOnlyList<MonitorInfo> monitors)`: Rotation ±90 wrapping 0..270; Position cycles LockdownBar → Middle → Backbox (no wrap: clamps); NudgeAlong/NudgeToward ±10; Size ±10 within 50..200; Opacity ±10 within 30..100; Monitor = next/previous in the list, wrapping (current by `FindMonitor`).
  - `void CabSoundEngine.ApplyMenu(MenuEffect e, IReadOnlyList<MonitorInfo> monitors, long nowMs)`: TableVolume/Backbox/Front/Rear/GlobalVolume → same as `TableUp/Down`, `BackglassUp/Down`, `FrontUp/Down`, `RearUp/Down`, `GlobalUp/Down` but **no `ShowPopup`**; NightMode → `SetNightMode(dir > 0)`; Reset → `Reset(CurrentTable, nowMs)`; display rows → `SetOverlay(e.Window, OverlayEditor.Step(...))`. (Refactor `ChangeVolume/ChangeSsf/ChangeGlobal` with a `bool popup` parameter.)
  - `ControlLayouts.PinVolKeys`: `.. Ctrl(CabAction.OpenMenu, 0xAF)`. `ButtonPresses` never repeats `OpenMenu`.

- [ ] **Step 1:** Tests: engine `ApplyMenu_Backbox_ChangesWithoutPopup` (+1 → BackglassDb +1, no `ShowPopup`); `ApplyMenu_RespectsBoostLimit` (+3 stays +3); `ApplyMenu_GlobalRow_ChangesNightInNightMode`; `ApplyMenu_NightMode_LeftOffRightOn`; `ApplyMenu_Reset`; `ApplyMenu_Rotation_ChangesMenuPlacement`. Editor: `Rotation_Wraps` (270 +1 → 0), `Size_Clamps` (200 +1 → 200), `Opacity_Clamps` (30 −1 → 30), `Monitor_CyclesAndWraps`, `Position_Clamps`. Layouts: `CtrlVolumeUp_OpensMenu` (both Ctrls); `VolumeUpAlone_StillTableUp`. Presses: `OpenMenu_DoesNotRepeat` (Ctrl down, VolUp down → `[OpenMenu]`, Tick 1000 → empty).
- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** All PASS.
- [ ] **Step 5:** Commit `feat: engine applies menu effects; Magna+Vol Up opens menu`.

### Task 10: `MenuWindow` + menu mode in `Workers` (main page)

**Files:**
- Create: `src/CabSound.App/MenuWindow.cs`
- Modify: `src/CabSound.App/Workers.cs`, `src/CabSound.App/CabSoundApp.cs`

**Interfaces:**
- Consumes: `OverlayMenu`, `MenuSession`, `MenuHoldBack`, `MenuKeys.FromVpx(ConflictChecker.FromVpxIni(...))` (read `%APPDATA%\VPinballX\VPinballX.ini` once at start, read-only), `KeySender.Tap`, `engine.ApplyMenu`, `OverlayLayout.Place`, `EngineState`.
- Produces: `MenuWindow.Show(OverlayMenu menu, EngineState s)`, `MenuWindow.HideMenu()`, `MenuWindow.Place(OverlayPlacement p)`; `Workers.MenuChanged` event (`Action<OverlayMenu?>`, null = closed), raised on the input thread; Workers keeps the latest table key (volatile) for `pauseTable = key.StartsWith("VP.")`.

- [ ] **Step 1:** `MenuWindow`: same window styles as `Popup`; Viewbox + `RotateTransform`; header = table name; one line per `OverlayMenu.Rows(page)`: label + value from `EngineState` (Backbox/Front/Rear as `+2 dB`, orange at -cut/+boost; Global row label "Night volume" in night mode; Night mode On/Off; Reset shows "Press again to reset" when armed; Display rows show the `EditingWindow` placement's values); selected row highlighted; footer `Flippers: move · Magna: change · Start: close`.
- [ ] **Step 2:** `Workers.InputLoop`: hook `HoldBack = (vk, down) => IsVolumeKey(vk) || holdBack.Decide(vk, down)`. Every key → `session.Key(...)`. Closed: key-downs → `presses` as today; an `OpenMenu` action → `menu = new OverlayMenu(now)`, `holdBack.SetActive(true)`, handle `session.Open(pauseTable, now)` signals, raise `MenuChanged`. Open: key-downs skip `presses` (ups still go to it); `presses.Tick` output ignored. Signals: `Command` → `menu.Handle` → effect → `Run((e, t) => e.ApplyMenu(effect, monitors, t))`; `TapPause` → `KeySender.Tap(keys.Pause)`; `Close`/`menu.IsClosed` (also checked after `menu.Tick`) → `session.Close()`; table key changed since open → `session.Close(tableStillRunning: false)`; then, `holdBack.SetActive(false)`, `MenuChanged(null)`. No `MenuKeys` → OpenMenu logged once ("VPX menu keys not found"), menu not opened.
- [ ] **Step 3:** `CabSoundApp`: create `MenuWindow` from `Overlays.Menu`; `MenuChanged`/`StateChanged` → dispatcher → show/refresh/hide; `menuWindow.Place(s.Overlays.Menu)`.
- [ ] **Step 4:** `dotnet build src\CabSound.App` → 0 errors; Core tests PASS.
- [ ] **Step 5:** Commit `feat: on-screen menu window and menu mode`.
- [ ] **Step 6 (owner, cabinet):** publish; in a VPX table: Magna + Vol Up opens, table pauses after magna release; flippers move, magnas change (hear it); flippers/magna/Start do nothing in VPX; Start closes and resumes; no stuck magna; Vol Up closes; 15 s idle closes; Esc exit closes the menu; no flipper lag after closing.

### Task 11: Display page live preview + Display tab

**Files:**
- Create: `src/CabSound.App/DisplayView.cs`
- Modify: `src/CabSound.App/MainWindow.cs`, `src/CabSound.App/CabSoundApp.cs`, `src/CabSound.App/Popup.cs`

**Interfaces:**
- Consumes: `Popup.ShowSample(bool)`, `engine.SetOverlay`, `OverlayEditor` value ranges, `Monitors.All()`, `EngineState.Overlays`.
- Produces: `DisplayView(Workers workers)` with `ShowState(EngineState s)`.

- [ ] **Step 1:** Sample pop-up: while the menu is on the Display page with `EditingWindow == Popup`, `popup.ShowSample(true)` (text "Sample" / "Pop-up position", no fade, follows placement changes); off when leaving the page or closing.
- [ ] **Step 2:** `DisplayView` (tab "Display" after Calibration): choice Pop-up / Menu; Monitor combo (`Monitors.All()` names + size); Rotation combo 0/90/180/270; Position combo; Nudge along / toward sliders (−1000..1000, step 10); Size slider 50–200; Opacity slider 30–100; "Preview" button (shows that window on its monitor for 5 s; for the menu, a read-only sample menu). Each change → `workers.Run((e, t) => e.SetOverlay(kind, p, t))`; values follow `ShowState`.
- [ ] **Step 3:** `dotnet build src\CabSound.App` → 0 errors; Core tests PASS.
- [ ] **Step 4:** Commit `feat: display page preview and Display tab`.
- [ ] **Step 5 (owner, cabinet):** Display page and tab move/rotate/resize/fade both windows live; monitor switch works; settings kept after restart.

### Task 12: Docs + handoff

**Files:**
- Modify: `PLAN.md` (step F done, controls line "Magna + Vol Up = menu"), `HANDOFF.md`, `CLAUDE.md` (test count), spec status line.

- [ ] **Step 1:** `run-tests.bat` → `Failed: 0`; note the count.
- [ ] **Step 2:** Update docs with what the owner confirmed on the cabinet and any deferred minors.
- [ ] **Step 3:** Commit `docs: step F done`.
