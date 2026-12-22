# Changelog

All notable changes to Clip Rotator. Versions follow [Semantic Versioning](https://semver.org/).

## [1.1.3] — 2026-12-22

### Changed
- README: the section on using more than one scene now covers both setups. Share one Browser source to keep the clips going when you switch straight between scenes, or use separate sources to start fresh on each one. It also explains that a shared source keeps its timer running.

### Upgrading
- Nothing to do if you're already on 1.1.0 or later. `install.sb` only has a new version label.

## [1.1.2] — 2026-12-22

### Changed
- The README and settings page now describe Clip Rotator as something for any scene (Starting Soon, BRB, Ending), not just Starting Soon. Nothing changes in how it works.
- README: new section on using it on more than one scene, with the same or different settings.

### Upgrading
- Nothing to do if you're already on 1.1.0 or 1.1.1. Only wording changed, including the description inside `install.sb`.

## [1.1.1] — 2026-12-22

First public release. The overlay, settings page and Streamer.bot action work exactly as in 1.1.0.

### Added
- MIT license.
- README: what you need, how to download it, and a notice that clip playback is unofficial.

### Upgrading
- Nothing to do if you're already on 1.1.0. `install.sb` only has a new version label.

## [1.1.0] — 2026-11-17

### Added
- **Start delay** (`startDelay`, in seconds): after the scene goes live, wait this long before the first clip appears. Clips load during the wait, so the first one is already buffered and starts the moment the delay ends. The `minutes` timer starts with that first clip, so the delay doesn't use up clip time. Use it to line the player up with a timed cue elsewhere on the scene.
- `config.html`: a **Wait before the first clip** field with presets (none, 10 sec, 30 sec, 1 min, 2 min, 5 min). The summary sentence under it now covers both the delay and the minutes.

### Fixed
- The grey "loading clips…" badge now disappears as soon as the first clip arrives. Before, with a start delay set, it stayed on screen for the whole wait.

### Upgrading
- Replace `overlay.html` and `config.html`, then open `config.html` and click **Save config.js** to add the new setting. An older `config.js` keeps working, with no delay. The Streamer.bot action didn't change, so re-importing `install.sb` is optional.

## [1.0.0] — 2026-11-16

First release.

- Plays your Twitch clips back to back on a Starting Soon (or BRB / Ending) scene, for a set number of `minutes`. It starts by itself when the scene goes live; no chat command needed.
- The Streamer.bot action **Clip Rotator - Load Clips** (`install.sb`) uses Streamer.bot's existing Twitch login, so there are no API keys. The overlay runs it over the WebSocket server.
- Clip choice: random, most viewed first, or newest first. Filters for clip length, date range, featured clips only, and how many top clips to pick from.
- Player: the next clip is preloaded and crossfades in. If there are fewer clips than the time set, they loop in a fresh order with no clip repeating back to back. Clips that won't play are skipped.
- Option to let the last clip finish or fade out right on time, and to run a Streamer.bot action when the clips finish.
- `config.html` settings page with a live preview and a connection test that also checks the action was imported. Test mode plays fake clips so you can position the player without Streamer.bot.
- Your live `config.js` is git-ignored because it can hold your WebSocket password; defaults are in `config.example.js`.

[1.1.3]: https://github.com/404droidsnotfound/random-twitch-clip-generator/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/404droidsnotfound/random-twitch-clip-generator/compare/v1.1.1...v1.1.2
[1.1.1]: https://github.com/404droidsnotfound/random-twitch-clip-generator/compare/c827ca2...v1.1.1
[1.1.0]: https://github.com/404droidsnotfound/random-twitch-clip-generator/compare/e074a87...c827ca2
[1.0.0]: https://github.com/404droidsnotfound/random-twitch-clip-generator/commit/e074a87
