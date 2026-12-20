# Launcher Tick Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A light tick on the front exciters for each flipper/magna press in VPX 10.9's own launcher.

**Architecture:** Core gets the tick sound (`LauncherTick`, a sample source like `TestTone`) and the press rule
(`TickPresses`, repeat filter + left/right). Platform gets `TickPlayer`, a WASAPI shared output that stays open while
the launcher shows. `Workers` opens/closes it from the table thread and triggers ticks from the input thread; the Sound
tab gets an on/off box and a volume list.

**Tech Stack:** .NET 10, C#, xUnit, NAudio (WASAPI), WPF.

**Spec:** `docs/superpowers/specs/2026-12-01-launcher-tick-design.md`

## Global Constraints

- TDD: tests first for all Core code. Run `dotnet test tests\CabSound.Core.Tests`; all must pass (877 before).
- Launcher = `LauncherStartBlock.IsLauncher(key, TableWatcher.Is109)` (key "Visual Pinball" + 10.9). Nowhere else.
- Left flipper / left magna → `Speaker.FrontLeft` (ch 4); right flipper / right magna → `Speaker.FrontRight` (ch 5).
- Keys are VPX's own (`Workers.ReadVpxMenuKeys()`), never CabSound's custom menu keys.
- First press only: a key-down counts only after that key's up. No tick while CabSound's menu is open.
- The keyboard hook only observes for this; nothing new is held back.
- Levels never above `TestTone.MaxLevelDb` (−6 dBFS).
- Commits only with the owner's OK, adding only this plan's files (the branch has unrelated uncommitted work).

## Review Focus

1. Holding a flipper (Windows key auto-repeat) → one tick, not a stream. (Task 2 test.)
2. Flipper held while CabSound's menu opens/closes → no stray tick on close; next real press ticks. (Task 2 test.)
3. Old settings file without the new fields → tick on at −24 dBFS; defaults not written to the file. (Task 3 test.)
4. Sound card unplugged or missing while in the launcher → no crash, one log line, reopens on next sync. (Task 4, manual.)
5. Two quick presses → second tick restarts cleanly, no clipping above the level. (Task 1 test.)

---

### Task 1: Tick sound (`LauncherTick`)

**Files:**
- Create: `src/CabSound.Core/LauncherTick.cs`
- Test: `tests/CabSound.Core.Tests/LauncherTickTests.cs`

**Interfaces:**
- Produces: `public sealed class LauncherTick(int sampleRate, int channels, double levelDb)`;
  `public void Trigger(Speaker speaker)`; `public int Read(float[] buffer, int offset, int count)` (interleaved floats,
  same contract as `TestTone.Read`; silence when idle, always returns full count);
  `public const int DefaultDb = -24`; `public static IReadOnlyList<int> LevelChoices { get; } = [-36, -30, -24, -18, -12]`.

Sound: 3000 Hz sine starting at phase 0, envelope `exp(-t / 0.002)`, ends at 12 ms (hard zero after). Per-channel
state; a new `Trigger` on a channel restarts it. `Trigger` and `Read` run on different threads: guard with a lock.
Constructor throws like `TestTone` for `levelDb > TestTone.MaxLevelDb` and for `channels < 8`.

- [ ] **Step 1: Write the failing tests**
  - `Idle_IsSilent`: new tick, read 48000 frames (8 ch) → every sample 0.
  - `Trigger_FrontLeft_PlaysOnlyChannel4_ForAbout12ms`: trigger FrontLeft, read 1 s → ch 4 peak > 0; all other
    channels 0; ch 4 is 0 from frame 0.013×48000 on.
  - `Trigger_FrontRight_PlaysChannel5`.
  - `Peak_NeverAboveLevel`: level −24 → peak ≤ 10^(−24/20) + 1e-6, and > 0.5 × that.
  - `TriggerAgainMidTick_Restarts`: trigger, read 240 frames, trigger again, read 1 s → ch 4 has non-zero samples
    after frame 240 + 400 (the restart), all zero from frame 240 + 625; peak still ≤ level.
  - `LevelAboveMax_Throws`: `new LauncherTick(48000, 8, -3)` → `ArgumentOutOfRangeException`.
- [ ] **Step 2:** `dotnet test tests\CabSound.Core.Tests --filter LauncherTickTests` → fails (type missing).
- [ ] **Step 3:** Implement `LauncherTick` as above.
- [ ] **Step 4:** Same command → PASS.
- [ ] **Step 5:** Commit (owner's OK): `feat: launcher tick sound`.

### Task 2: Press rule (`TickPresses`)

**Files:**
- Create: `src/CabSound.Core/TickPresses.cs`
- Test: `tests/CabSound.Core.Tests/TickPressesTests.cs`

**Interfaces:**
- Consumes: `MenuKeys` (LeftFlipper, RightFlipper, LeftMagna, RightMagna), `Speaker`.
- Produces: `public sealed class TickPresses(MenuKeys keys)`;
  `public Speaker? Key(int vk, bool down, bool active)` → speaker to tick, or null. Tracks held keys for every
  event (also when inactive), so a held key never ticks again until released. Single-threaded (input thread).

- [ ] **Step 1: Write the failing tests** (keys: `new MenuKeys(0xA0, 0xA1, 0xA2, 0xA3, 0x31, 0x50)`)
  - `LeftFlipper_Down_TicksFrontLeft` / `RightMagna_Down_TicksFrontRight` (Theory over the four keys).
  - `Up_NeverTicks`.
  - `AutoRepeat_TicksOnce`: down, down, down (active) → FrontLeft, null, null; up; down → FrontLeft.
  - `Inactive_NoTick`: down with active false → null.
  - `HeldWhileInactive_NoTickWhenActiveAgain`: down (inactive), down (active, repeat) → null; up; down (active) → tick.
  - `OtherKeys_NoTick`: Start (0x31), 'A' → null.
- [ ] **Step 2:** `dotnet test tests\CabSound.Core.Tests --filter TickPressesTests` → fails.
- [ ] **Step 3:** Implement with a `HashSet<int>` of held keys.
- [ ] **Step 4:** Same command → PASS.
- [ ] **Step 5:** Commit (owner's OK): `feat: launcher tick press rule`.

### Task 3: Settings

**Files:**
- Modify: `src/CabSound.Core/SoundSettings.cs` (record parameters + summary)
- Test: `tests/CabSound.Core.Tests/SoundSettingsTests.cs`

**Interfaces:**
- Produces on `SoundSettings`: `bool LauncherTickOff = false` (`JsonIgnore WhenWritingDefault`),
  `int? LauncherTickDb = null` (`JsonIgnore WhenWritingNull`, null = `LauncherTick.DefaultDb`), and
  `public int TickDb => LauncherTickDb ?? LauncherTick.DefaultDb`. "Off" (not "On") so a missing field means on.

- [ ] **Step 1: Write the failing tests**
  - `LauncherTick_DefaultsOnAtMinus24`: `new SoundSettings()` → `LauncherTickOff == false`, `TickDb == -24`.
  - `LauncherTick_DefaultsNotWritten`: `JsonSerializer.Serialize(new SoundSettings())` contains neither
    `LauncherTickOff` nor `LauncherTickDb`.
  - `LauncherTick_RoundTrips`: `new SoundSettings(LauncherTickOff: true, LauncherTickDb: -30)` serialize → deserialize equal.
  - `Defaults_AreOriginal_DipOn_NotSwapped` must still pass unchanged.
- [ ] **Step 2:** `dotnet test tests\CabSound.Core.Tests --filter SoundSettingsTests` → fails.
- [ ] **Step 3:** Add the two parameters at the end of the record and `TickDb`.
- [ ] **Step 4:** Full `dotnet test tests\CabSound.Core.Tests` → all pass (data file tests included).
- [ ] **Step 5:** Commit (owner's OK): `feat: launcher tick settings`.

### Task 4: Player (`TickPlayer`)

**Files:**
- Create: `src/CabSound.Platform/TickPlayer.cs`

**Interfaces:**
- Consumes: `LauncherTick`, `AudioDevice.Find`, `SamplePlayback.Problem`, `SampleProvider` (as in `NoisePlayer`).
- Produces: `public sealed record TickWanted(string? CardId, string CardName, int LevelDb)`;
  `public sealed class TickPlayer : IDisposable` with
  `public string? Sync(TickWanted? wanted)` — null = close; same as now = nothing; different (card or level) = close and
  reopen. Returns null when fine, else the reason it couldn't open (nothing throws).
  `public void Tick(Speaker s)` — no-op when closed. Thread-safe (lock), like `NoisePlayer`.

Output: `new WasapiOut(device, AudioClientShareMode.Shared, true, 30)` (30 ms latency) playing
`new LauncherTick(format.SampleRate, format.Channels, levelDb).Read` through `SampleProvider`. On `PlaybackStopped`
with an exception: release and forget the current `TickWanted`, so the next `Sync` reopens.

No unit tests (hardware); covered by the build and the cabinet check in Task 5.

- [ ] **Step 1:** Implement `TickPlayer`.
- [ ] **Step 2:** `dotnet build src\CabSound.App` → 0 errors.
- [ ] **Step 3:** Commit (owner's OK): `feat: launcher tick player`.

### Task 5: Wiring + Sound tab

**Files:**
- Modify: `src/CabSound.App/Workers.cs` (InputLoop, TableLoop, UpdateStatus, Stop)
- Modify: `src/CabSound.App/SoundView.cs` (one CheckBox + one ComboBox, after the EQ boxes)
- Modify: `HANDOFF.md`, `CLAUDE.md` (one line each: launcher tick built, cabinet check open)

**Interfaces:**
- Consumes: `TickPresses.Key`, `TickPlayer.Sync/Tick`, `TickWanted`, `SoundSettings.LauncherTickOff/TickDb`,
  `LauncherTick.LevelChoices`, `EngineState.SoundCardId/SoundCardName/Sound`.

Workers:
- `UpdateStatus` publishes `engine.State` sound card + sound settings into a `volatile` field (as `_controls`).
- `TableLoop`: after `_launcherShowing` is set, `player.Sync(_launcherShowing && !LauncherTickOff ? new TickWanted(id, name, TickDb) : null)`;
  log the returned reason only when it changes. `Stop` (after threads join) disposes the player.
- `InputLoop`: build `TickPresses` from `vpxMenuKeys` (none if null: log once "Launcher tick: VPX keys not found").
  For every dequeued key, before the capture/menu handling:
  `active = _launcherShowing && !tickOff && _menu is null && _capture is null`;
  `if (ticks.Key(k.Vk, k.Down, active) is { } s) player.Tick(s);`

Sound tab:
- CheckBox "Tick on flipper presses in VPX 10.9's launcher" → `Change(s => s with { LauncherTickOff = !on })`.
- ComboBox "Tick volume" with `LevelChoices` shown as "−24 dB" → `Change(s => s with { LauncherTickDb = db })`;
  disabled when the tick is off. `ShowState` sets both (inside `_showing`, like the others).

- [ ] **Step 1:** Wire Workers and the Sound tab as above.
- [ ] **Step 2:** `run-tests.bat` → all tests pass; `dotnet build src\CabSound.App` → 0 errors.
- [ ] **Step 3:** Publish the app the usual way (see HANDOFF.md) and update HANDOFF.md / CLAUDE.md.
- [ ] **Step 4: Owner's cabinet check:** in 10.9's launcher each flipper press ticks once on its side's front
  exciter; holding scrolls with one tick; no tick in a table, in Popper or with CabSound's menu open; volume list and
  off box work; tune the default level by ear (change `DefaultDb` if needed).
- [ ] **Step 5:** Commit (owner's OK): `feat: launcher tick wiring and Sound tab`.
