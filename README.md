# Clip Rotator

**Your Twitch clips, back to back, on any OBS scene — automatically.**

Put it on your Starting Soon, BRB or Ending scene, or anywhere else you want content to keep flowing while you're away. When you switch to that scene in OBS, Clip Rotator picks a random set of your clips and plays them one after another for the number of minutes you choose, then fades out. No chat command, no button: switching to the scene is the trigger.

It runs through [Streamer.bot](https://streamer.bot), which already has your Twitch login, so there are no API keys or developer accounts to set up.

**You need:**

- [OBS Studio](https://obsproject.com)
- [Streamer.bot](https://streamer.bot), connected to your Twitch account
- Some clips on your Twitch channel

> [!IMPORTANT]
> **Clip playback is unofficial.** Twitch has no official API for clip video files, so Clip Rotator gets them through the undocumented endpoint that Twitch's own web player uses. Twitch could change or block it at any time, and using it may not be allowed by Twitch's terms. Use it at your own risk. This project is not affiliated with or endorsed by Twitch, OBS or Streamer.bot.

---

## How it works

```
OBS switches to a scene with Clip Rotator on it
  └─ browser source reloads overlay.html
       └─ overlay connects to Streamer.bot (WebSocket) and runs the
          "Clip Rotator - Load Clips" action, passing your config.js settings
            └─ action fetches your clips from Twitch, shuffles them, and sends
               enough to cover your minutes back to the overlay, one at a time
                 └─ overlay plays them back to back (next clip preloaded,
                    crossfaded), stops when the time is up
```

- The first clip starts within a second or two. The rest keep loading in the background while it plays.
- If you have fewer clips than the time you asked for, they loop in a fresh order, and the same clip never plays twice in a row.
- A clip that fails to play is skipped.

---

## Install (~5 minutes)

### 1. Download it and import into Streamer.bot

1. On this page click **Code → Download ZIP**, then unzip it into a folder that won't move.
2. In Streamer.bot click **Import**, drag in `install.sb`, then click **Import**.
3. You now have an action called **Clip Rotator - Load Clips** (group *Clip Rotator*). It has **no triggers on purpose**, because the overlay runs it. Don't rename it.

### 2. Make sure the WebSocket server is on

In Streamer.bot open **Servers/Clients → WebSocket Server**. It should be running (tick **Auto Start**). Note the port if it isn't `8080`, and the password if **Authentication** is ticked.

### 3. Add the overlay to a scene

1. Keep `overlay.html`, `config.html` and your `config.js` **together in one folder** that won't move. (No `config.js` yet? Copy `config.example.js` to `config.js`, or let `config.html` save one in Step 4. **Don't share your `config.js`**: it can hold your WebSocket password, which is why it's git-ignored.)
2. In OBS, on the scene where you want clips: **Sources → + → Browser**, and name it `Clip Rotator`.
3. Tick **Local file** and pick `overlay.html`. Set Width × Height to your canvas size (usually `1920 × 1080`).
4. Tick both of these. **They are what make it start on its own:**
   - ✅ **Shutdown source when not visible**
   - ✅ **Refresh browser when scene becomes active**
5. *(Recommended)* Tick **Control audio via OBS** so clip audio shows up in your mixer.

### 4. Set your minutes (and anything else)

Double-click **`config.html`**. It opens in your browser as a settings page:

- **How long to play clips**: type the minutes or click a preset (1 / 3 / 5 / 10 / 15 / 20 / 30). `0` means keep playing until you switch scenes.
- **Wait before the first clip**: an optional delay in seconds after the scene goes live, with presets from 10 seconds to 5 minutes. Clips load during the wait, so the first one starts the moment it ends.
- **Which clips**: your own channel by default. You can also set the order (random, most viewed, or newest), clip length limits, a date range, or featured clips only.
- **Player**: position, width (1920 = full screen), volume, where the clip title shows, and a progress bar.
- **Branding**: accent color and font, with a live preview.
- **⚡ Test connection**: checks the port and password, *and* that the action was imported.
- **💾 Save config.js**: save it over the old one next to `overlay.html`.

Then in OBS: right-click the source → **Properties** → **Refresh cache of current page**.

> Tip: tick **Test mode** in `config.html` to play fake clips without Streamer.bot, so you can position and size the player. Turn it off when you're done.

### 5. Try it

Switch to the scene. Clips should appear within a few seconds (after your delay, if you set one).

---

## Using it on more than one scene

There are two ways to do this, depending on what should happen when you switch straight from one clip scene to another, for example from Starting Soon to BRB.

### Keep the clips going across scenes (one shared source)

Set up the source on your first scene (Step 3). On each other scene, use **Sources → + → Browser → Add Existing** and pick that same source.

- Switching straight between these scenes doesn't interrupt anything: the current clip carries on where it was.
- **The timer carries on too.** If your minutes run out on Starting Soon, switching straight to BRB won't start more clips. Set the minutes to `0` to keep clips playing until you leave these scenes.
- Going to a scene without the source, such as your live scene, and coming back starts a fresh set of clips.

### Start fresh on each scene (separate sources)

Repeat Step 3 on each scene, creating a **new** Browser source each time. Each scene then has its own clips, timer and delay.

- **Same settings everywhere:** point every source at the same `overlay.html`.
- **Different settings per scene:** make a copy of the folder for each scene, and use the `config.html` in that copy to save its settings. For example, Starting Soon could play 10 minutes after a 30-second delay, while BRB uses `0` minutes to keep playing until you're back.

---

## Optional: do something when the clips finish

In `config.html`, under **When the clips finish**, enter the exact name of any Streamer.bot action. The overlay runs it when the time is up. For example, make an action with an **OBS → Set Active Scene** sub-action that switches you to your live scene.

---

## Settings reference (`config.js`)

| Setting | What it does | Default |
| --- | --- | --- |
| `minutes` | Minutes of clips once the scene goes live (`0` = until you switch scenes) | `10` |
| `startDelay` | Seconds to wait after the scene goes live before the first clip. Clips load during the wait, so the first one starts instantly. The `minutes` timer starts with that first clip | `0` |
| `finishLastClip` | `true` = the clip playing at the time limit finishes; `false` = fade out right on time | `true` |
| `channel` | Whose clips. Empty = yours | `""` |
| `order` | `random`, `popular` (most viewed first), `recent` (newest first) | `random` |
| `maxClipSeconds` / `minClipSeconds` | Skip clips longer / shorter than this (`0` = no limit) | `60` / `0` |
| `days` | Only clips from the last N days (`0` = all time) | `0` |
| `featuredOnly` | Only clips you've marked Featured on Twitch | `false` |
| `poolSize` | How many of your top clips to choose from (1–500) | `100` |
| `position` | `center`, `top`, `bottom`, `top-left`, `top-right`, `bottom-left`, `bottom-right` | `center` |
| `width` | Player width in px (320–1920) | `1280` |
| `volume` | 0.0–1.0 | `0.6` |
| `info` | Clip title / clipper / game / views: `below`, `overlay`, `none` | `below` |
| `progressBar` | Thin progress bar along the bottom of the video | `true` |
| `accent`, `font` | Branding: any CSS color, any Google Font name | purple, system |
| `port`, `password`, `host` | Streamer.bot WebSocket server | `8080`, `""`, `127.0.0.1` |
| `onFinishAction` | Streamer.bot action to run when clips finish | `""` |
| `test` | Fake clips, no Streamer.bot needed | `false` |

Every setting also works as a URL option on the source (untick *Local file* and use `file:///C:/path/overlay.html?minutes=5&test=1`). URL options win over `config.js`.

---

## If something doesn't work

The overlay shows a small badge in its top-left corner that says what's wrong. Fix what it says and the badge disappears.

| Badge / symptom | Try this |
| --- | --- |
| *can't reach Streamer.bot* | WebSocket Server isn't running, or the port is wrong. Use **⚡ Test connection** in `config.html`. |
| *couldn't run the Streamer.bot action* | `install.sb` isn't imported, or the action was renamed. It must be called exactly **Clip Rotator - Load Clips**. |
| *no clips matched your settings* | Loosen the filters: a longer `maxClipSeconds`, `days: 0`, `featuredOnly: false`. |
| *no clips arrived* | Check the Streamer.bot **Logs** tab for `[ClipRotator]` lines. Is Streamer.bot connected to Twitch? |
| Clips don't start when I switch scenes | Make sure **Refresh browser when scene becomes active** is ticked on the source (Step 3). |
| Clips play every time but are always the same | They're random each load. If your pool is tiny, raise `poolSize` or widen `days`. |
| Silent | Check **Control audio via OBS**, the mixer, and `volume`. |
| Changed settings, nothing happened | OBS caches the page: source **Properties** → **Refresh cache of current page**. |

> **If clips stop loading altogether:** Twitch may have changed its web player endpoint (see the note at the top). Clip Rotator tries to recover by itself if only Twitch's client ID changed. After a bigger change, clips that can't be loaded are skipped, and the `[ClipRotator]` log line explains why.

---

## License

[MIT](LICENSE). Use it, change it and share it; just keep the copyright notice. The license covers this project's code, not the clips it plays or your use of Twitch.

See [CHANGELOG.md](CHANGELOG.md) for what's new in each version.

---

<details>
<summary><strong>For maintainers</strong></summary>

- `streamer-bot/clip-rotator.cs`: the action code. This is the source of truth.
- `overlay.html`: the OBS browser source. Connects and authenticates, subscribes to `General/Custom`, sends `DoAction` with `rotatorRequest` (a per-load id) and `rotatorConfig` (JSON settings), and plays the `cliprotator.clip` / `cliprotator.done` / `cliprotator.error` broadcasts that match its request id.
- `config.js` / `config.html`: settings file and its point-and-click builder. Keep the builder's generated template in sync with `config.js`.
- `install.sb`: **generated**. Rebuild with `tools/build-install-sb.ps1 -Version X.Y.Z`.
- `tools/compile-check.ps1`: compiles the `.cs` with the C# 5 compiler against a stub of the CPH API. Run it after any change.

</details>
