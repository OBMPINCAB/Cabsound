# Launcher tick — design (2026-12-01)

## Intent
In VPX 10.9's own launcher, a flipper (or magna) press gives a light tick on the cabinet, so browsing the
wheel feels like a machine. A confirmation, not a flipper hit. 10.9 themes can't add navigation sounds
(docs/Frontend.md: only per-table `(Audio)` / `(AudioLaunch)`), so CabSound does it.

## Goals
- Light, short tick per press: left flipper / left magna → Front left exciter (ch 4), right → Front right (ch 5)
  (`Speakers`, through Equalizer APO like table sound).
- Only in the 10.9 launcher: `TableWatcher` key = "Visual Pinball" and `TableWatcher.Is109` (log says no table playing).
- First press only: auto-repeat key-downs while held don't tick (a down only counts after its up).
- Sound tab: on/off (default on) and tick volume.

## Non-goals
- Ticks in Popper, in a running table, in 10.8, or while CabSound's own menu is open.
- Matching the wheel's held-scroll steps (CabSound can't see them).
- Telling the launcher's menus apart from the wheel: they tick too (accepted).

## Anti-goals
- A late tick (noticeably after the press) or a thump that drives the sub/shaker.
- Any delay or lost input for VPX: the keyboard hook only observes, never holds keys back for this.

## Approaches
- **Chosen: keep the card open while in the launcher.** A WASAPI shared output (low latency buffer) runs a
  source that plays silence until a tick is triggered; opened on entering the launcher, closed on table start / exit.
- Open the card per press (as `NoisePlayer` does): rejected, ~100 ms+ delay per tick.
- Windows system sound / `PlaySound`: rejected, goes to the backbox (L R), not the exciters.

## Decided (owner)
- Light tick. First press only. Magna buttons tick too. Menus ticking is fine.

## Builder's calls (Claude, correctable)
- Core: `LauncherTick` — synthesized tick (a few ms decaying click, high enough not to drive the CSD sub/shaker),
  `Trigger(channel)` + `Read(...)` like `TestTone`; `TickPresses` — decides tick/no tick from (vk, down, launcher
  active, menu open, enabled) with repeat filtering. Both unit-tested first (TDD).
- Keys: VPX 10.9's flipper/magna keys from its ini (`Vpx109Input`), as the menu already reads them.
- Platform: a long-lived player (separate from `NoisePlayer`, which stays one-shot for the speaker check).
- Settings: `SoundSettings` gains `LauncherTick` (bool, default true) and `LauncherTickDb` (default to be tuned on
  the cabinet), written only when not default, like the other newer fields.
- Card busy / not found: no tick, no error pop-ups (status line only).
