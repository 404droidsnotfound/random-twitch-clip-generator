/* ===================================================================
   Clip Rotator settings -- DEFAULTS
   ===================================================================
   Copy this file to config.js (same folder as overlay.html), or just
   open config.html and click "Save config.js" -- it writes one for you.

   config.js is git-ignored because it can hold your Streamer.bot
   WebSocket password.

   After changing config.js, refresh the source in OBS: right-click the
   Clip Rotator source -> Properties -> "Refresh cache of current page".
   =================================================================== */

window.CLIPROTATOR = {

  /* ---- how long to play clips ------------------------------------- */

  minutes: 10,            // minutes of clips once the scene goes live (0 = keep going until you switch scenes)
  finishLastClip: true,   // true = let the clip playing at the time limit finish; false = fade out right on time
  startDelay: 0,          // seconds to wait after the scene goes live before the first clip (0 = start right away)

  /* ---- which clips ------------------------------------------------- */

  channel: "",            // whose clips -- empty = your own channel
  order: "random",        // random, popular (most viewed first), recent (newest first)
  maxClipSeconds: 60,     // skip clips longer than this (0 = any length)
  minClipSeconds: 0,      // skip clips shorter than this (0 = any length)
  days: 0,                // only clips from the last N days (0 = all time)
  featuredOnly: false,    // true = only clips you've marked as Featured on Twitch
  poolSize: 100,          // how many of your top clips to pick from (1-500)

  /* ---- how the player looks ----------------------------------------- */

  position: "center",     // center, top, bottom, top-left, top-right, bottom-left, bottom-right
  width: 1280,            // player width in pixels (320-1920; 1920 = full screen, edge to edge)
  volume: 0.6,            // clip volume: 0.0 (mute) to 1.0 (full)
  info: "below",          // clip title & who clipped it: below (banner), overlay (on the video), none
  progressBar: true,      // thin bar showing how far through the current clip we are

  /* ---- branding ----------------------------------------------------- */

  accent: "#9146ff",      // frame + highlight color -- any CSS color
  font: "",               // any Google Font name ("Poppins", "Bangers") or installed font; empty = standard

  /* ---- Streamer.bot connection -----------------------------------
     Servers/Clients -> WebSocket Server in Streamer.bot. */

  port: 8080,
  password: "",           // only if "Authentication" is ticked
  host: "127.0.0.1",      // only if Streamer.bot runs on a different computer

  /* ---- when the time is up (optional) -----------------------------
     Name of a Streamer.bot action to run when the clips finish, e.g.
     one that switches OBS to your live scene. Empty = just fade out. */

  onFinishAction: "",

  /* ---- test mode -----------------------------------------------------
     true = play fake clips (no Streamer.bot needed) so you can size
     and position the player. Set back to false when done. */

  test: false

};
