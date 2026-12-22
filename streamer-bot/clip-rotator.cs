using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Clip Rotator — a self-running playlist of your Twitch clips for
// any OBS scene (Starting Soon, BRB, Ending...).
//
// You never trigger this action yourself. The overlay (overlay.html) calls it
// over Streamer.bot's WebSocket server ("DoAction") the moment its OBS scene
// becomes active, passing its settings from config.js. This script picks
// enough clips to cover the configured number of minutes, resolves a playable
// video URL for each, and streams them back to that overlay one at a time, so
// the first clip starts playing within a second or two.
//
// Clip playback is resolved the same way SoClip does it (Twitch's own web
// player endpoint, with automatic client-id self-healing).
//
// NOTE: written deliberately without newer C# syntax (no $"...", no ?.) so it
// compiles everywhere, including older toolchains. Keep it that way.
public class CPHInline
{
    // Hard limits so a typo in config.js can't make this run for ages.
    private const int MaxPoolSize     = 500;  // clips fetched from Twitch to choose from
    private const int MaxResolvedClips = 120; // clips sent to the overlay per scene load

    private const string GqlEndpoint = "https://gql.twitch.tv/gql";
    // Twitch's public web-player client id (see SoClip). Rediscovered and
    // remembered automatically (global var cliprotator.gqlClientId) if Twitch
    // rotates it. Verified current as of 2026-06-05.
    private const string GqlClientId = "kimne78kx3ncx6brgo4mv6wki5h1ko";

    private string requestId = "";

    public bool Execute()
    {
        string rawCfg;
        CPH.TryGetArg("rotatorRequest", out requestId);
        CPH.TryGetArg("rotatorConfig", out rawCfg);
        if (requestId == null) requestId = "";

        JObject cfg;
        try { cfg = string.IsNullOrEmpty(rawCfg) ? new JObject() : JObject.Parse(rawCfg); }
        catch (Exception) { cfg = new JObject(); }

        double minutes      = Num(cfg, "minutes", 10, 0, 600);
        int maxClipSeconds  = (int)Num(cfg, "maxClipSeconds", 60, 0, 3600);
        int minClipSeconds  = (int)Num(cfg, "minClipSeconds", 0, 0, 3600);
        int days            = (int)Num(cfg, "days", 0, 0, 36500);
        int poolSize        = (int)Num(cfg, "poolSize", 100, 1, MaxPoolSize);
        bool featuredOnly   = Bool(cfg, "featuredOnly", false);
        string order        = Str(cfg, "order", "random").ToLowerInvariant();
        string channel      = Str(cfg, "channel", "").Trim().TrimStart('@');
        int slash = channel.LastIndexOf('/');
        if (slash >= 0) channel = channel.Substring(slash + 1);
        channel = channel.ToLowerInvariant();

        try
        {
            using (HttpClient http = new HttpClient())
            {
                http.Timeout = TimeSpan.FromSeconds(10);

                // Whose clips? config.js `channel`, or (default) the broadcaster
                // account Streamer.bot is logged in as.
                JObject user = channel.Length > 0
                    ? HelixGetFirst(http, "https://api.twitch.tv/helix/users?login=" + Uri.EscapeDataString(channel))
                    : HelixGetFirst(http, "https://api.twitch.tv/helix/users");
                if (user == null)
                {
                    Fail(channel.Length > 0
                        ? "couldn't find a Twitch channel called \"" + channel + "\""
                        : "couldn't look up your Twitch account — is Streamer.bot connected to Twitch?");
                    return false;
                }
                string userId = (string)user["id"];
                string login  = (string)user["login"];
                string displayName = (string)user["display_name"];
                if (string.IsNullOrEmpty(displayName)) displayName = login;

                List<JObject> pool = FetchPool(http, userId, poolSize, featuredOnly, days,
                    minClipSeconds, maxClipSeconds);
                if (pool.Count == 0 && featuredOnly)
                {
                    CPH.LogInfo("[ClipRotator] No featured clips matched for " + login + " — trying all clips.");
                    pool = FetchPool(http, userId, poolSize, false, days, minClipSeconds, maxClipSeconds);
                }
                if (pool.Count == 0)
                {
                    Fail("no clips matched your settings for " + displayName
                        + " (try a longer max clip length, or a wider date range)");
                    return false;
                }

                Order(pool, order);

                // Enough clips to cover the requested time, with a little slack
                // for clips that fail to play. minutes = 0 means "keep going".
                double neededSeconds = minutes > 0 ? minutes * 60.0 * 1.15 + 60.0 : double.MaxValue;
                Dictionary<string, string> games = LookupGames(http, pool);

                int sent = 0;
                double covered = 0;
                foreach (JObject clip in pool)
                {
                    if (sent >= MaxResolvedClips || covered >= neededSeconds) break;

                    string clipId = (string)clip["id"];
                    string videoUrl = ResolveVideoUrl(http, clipId, (string)clip["thumbnail_url"]);
                    if (videoUrl == null)
                    {
                        CPH.LogDebug("[ClipRotator] Skipping clip " + clipId + " — no playable URL.");
                        continue;
                    }

                    double duration = clip["duration"] == null ? 0.0 : (double)clip["duration"];
                    string gameId = (string)clip["game_id"];
                    string game = null;
                    if (!string.IsNullOrEmpty(gameId)) games.TryGetValue(gameId, out game);

                    JObject c = new JObject();
                    c["id"]          = clipId;
                    c["videoUrl"]    = videoUrl;
                    c["title"]       = (string)clip["title"];
                    c["duration"]    = duration;
                    c["creator"]     = (string)clip["creator_name"];
                    c["views"]       = clip["view_count"] == null ? 0 : (int)clip["view_count"];
                    c["createdAt"]   = (string)clip["created_at"];
                    c["game"]        = game ?? "";
                    c["channel"]     = displayName;

                    JObject msg = new JObject();
                    msg["type"] = "cliprotator.clip";
                    msg["requestId"] = requestId;
                    msg["index"] = sent;
                    msg["clip"] = c;
                    CPH.WebsocketBroadcastJson(msg.ToString(Formatting.None));

                    sent++;
                    covered += duration > 0 ? duration : 30;
                }

                if (sent == 0)
                {
                    Fail("found clips, but couldn't get a playable video for any of them (Twitch may have changed something — check for an update)");
                    return false;
                }

                JObject done = new JObject();
                done["type"] = "cliprotator.done";
                done["requestId"] = requestId;
                done["count"] = sent;
                done["seconds"] = Math.Round(covered);
                done["poolSize"] = pool.Count;
                CPH.WebsocketBroadcastJson(done.ToString(Formatting.None));

                CPH.LogInfo("[ClipRotator] Sent " + sent + " clips (~" + Math.Round(covered / 60.0, 1)
                    + " min) from " + login + "'s pool of " + pool.Count + ".");
                return true;
            }
        }
        catch (Exception ex)
        {
            CPH.LogError("[ClipRotator] " + ex.ToString());
            Fail("hit an error — check the Streamer.bot logs for [ClipRotator]");
            return false;
        }
    }

    // Tell the overlay (and the log) why there are no clips.
    private void Fail(string message)
    {
        CPH.LogInfo("[ClipRotator] " + message);
        JObject msg = new JObject();
        msg["type"] = "cliprotator.error";
        msg["requestId"] = requestId;
        msg["message"] = message;
        CPH.WebsocketBroadcastJson(msg.ToString(Formatting.None));
    }

    // ---------- clip pool ----------

    private List<JObject> FetchPool(HttpClient http, string userId, int poolSize, bool featuredOnly,
        int days, int minSeconds, int maxSeconds)
    {
        List<JObject> eligible = new List<JObject>();
        HashSet<string> seen = new HashSet<string>();
        string baseUrl = "https://api.twitch.tv/helix/clips?broadcaster_id=" + userId + "&first=100";
        if (featuredOnly) baseUrl += "&is_featured=true";
        if (days > 0)
        {
            // Helix defaults ended_at to started_at + 1 week, so both are required.
            DateTime now = DateTime.UtcNow;
            baseUrl += "&started_at=" + Uri.EscapeDataString(now.AddDays(-days).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture))
                     + "&ended_at="   + Uri.EscapeDataString(now.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        }

        string cursor = null;
        int fetched = 0;
        for (int page = 0; page < 10 && fetched < poolSize; page++)
        {
            string url = baseUrl + (cursor == null ? "" : "&after=" + Uri.EscapeDataString(cursor));
            JObject body = HelixGet(http, url);
            if (body == null) break;
            JArray data = body["data"] as JArray;
            if (data == null || data.Count == 0) break;

            foreach (JToken t in data)
            {
                JObject clip = t as JObject;
                if (clip == null) continue;
                fetched++;
                string id = (string)clip["id"];
                if (id == null || !seen.Add(id)) continue;
                double duration = clip["duration"] == null ? 0.0 : (double)clip["duration"];
                if (maxSeconds > 0 && duration > maxSeconds) continue;
                if (minSeconds > 0 && duration < minSeconds) continue;
                eligible.Add(clip);
                if (fetched >= poolSize) break;
            }

            JToken pag = body["pagination"];
            cursor = pag == null ? null : (string)pag["cursor"];
            if (string.IsNullOrEmpty(cursor)) break;
        }
        return eligible;
    }

    // random (default) | popular (most viewed first) | recent (newest first)
    private void Order(List<JObject> pool, string order)
    {
        if (order == "popular")
        {
            pool.Sort(delegate (JObject a, JObject b) { return ViewCount(b).CompareTo(ViewCount(a)); });
            return;
        }
        if (order == "recent")
        {
            pool.Sort(delegate (JObject a, JObject b)
            {
                return string.CompareOrdinal((string)b["created_at"] ?? "", (string)a["created_at"] ?? "");
            });
            return;
        }
        Random rng = new Random();
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            JObject tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
        }
    }

    private static long ViewCount(JObject clip)
    {
        return clip["view_count"] == null ? 0 : (long)clip["view_count"];
    }

    private Dictionary<string, string> LookupGames(HttpClient http, List<JObject> pool)
    {
        Dictionary<string, string> names = new Dictionary<string, string>();
        List<string> ids = pool.Select(c => (string)c["game_id"])
            .Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        for (int i = 0; i < ids.Count; i += 100)
        {
            string url = "https://api.twitch.tv/helix/games?id="
                + string.Join("&id=", ids.Skip(i).Take(100).Select(id => Uri.EscapeDataString(id)).ToArray());
            try
            {
                JObject body = HelixGet(http, url);
                JArray data = body == null ? null : body["data"] as JArray;
                if (data == null) continue;
                foreach (JToken g in data) names[(string)g["id"]] = (string)g["name"];
            }
            catch (Exception ex) { CPH.LogDebug("[ClipRotator] game lookup failed: " + ex.Message); }
        }
        return names;
    }

    // ---------- Helix ----------

    private JObject HelixGet(HttpClient http, string url)
    {
        HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("Authorization", "Bearer " + CPH.TwitchOAuthToken);
        req.Headers.Add("Client-Id", CPH.TwitchClientId);
        HttpResponseMessage resp = http.SendAsync(req).GetAwaiter().GetResult();
        string text = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode)
        {
            CPH.LogError("[ClipRotator] Helix " + url + " failed (" + (int)resp.StatusCode + "): " + text);
            return null;
        }
        return JObject.Parse(text);
    }

    private JObject HelixGetFirst(HttpClient http, string url)
    {
        JObject body = HelixGet(http, url);
        if (body == null) return null;
        JArray data = body["data"] as JArray;
        if (data == null || data.Count == 0) return null;
        return data[0] as JObject;
    }

    // ---------- clip video URLs (same approach as SoClip) ----------

    private string ResolveVideoUrl(HttpClient http, string clipId, string thumbnailUrl)
    {
        string fromGql = null;
        try { fromGql = ResolveViaGql(http, clipId); }
        catch (Exception ex) { CPH.LogDebug("[ClipRotator] GQL resolve failed: " + ex.Message); }
        if (!string.IsNullOrEmpty(fromGql)) return fromGql;

        if (!string.IsNullOrEmpty(thumbnailUrl))
        {
            int idx = thumbnailUrl.IndexOf("-preview-", StringComparison.Ordinal);
            if (idx > 0) return thumbnailUrl.Substring(0, idx) + ".mp4";
        }
        return null;
    }

    private string ResolveViaGql(HttpClient http, string clipId)
    {
        string clientId = CPH.GetGlobalVar<string>("cliprotator.gqlClientId", true);
        if (string.IsNullOrEmpty(clientId)) clientId = CPH.GetGlobalVar<string>("soclip.gqlClientId", true);
        if (string.IsNullOrEmpty(clientId)) clientId = GqlClientId;

        bool rejected;
        string url = GqlClipQuery(http, clientId, clipId, out rejected);
        if (url != null || !rejected) return url;

        string discovered = DiscoverGqlClientId(http);
        if (string.IsNullOrEmpty(discovered) || discovered == clientId) return null;
        CPH.LogInfo("[ClipRotator] Twitch web client id changed — now using " + discovered);
        CPH.SetGlobalVar("cliprotator.gqlClientId", discovered, true);
        return GqlClipQuery(http, discovered, clipId, out rejected);
    }

    private string GqlClipQuery(HttpClient http, string clientId, string clipId, out bool clientIdRejected)
    {
        clientIdRejected = false;

        JObject query = new JObject();
        query["query"] = "query($slug: ID!) { clip(slug: $slug) { "
            + "playbackAccessToken(params: {platform: \"web\", playerType: \"embed\"}) { signature value } "
            + "videoQualities { quality sourceURL } } }";
        JObject variables = new JObject();
        variables["slug"] = clipId;
        query["variables"] = variables;

        HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, GqlEndpoint);
        req.Headers.Add("Client-ID", clientId);
        req.Content = new StringContent(query.ToString(Formatting.None), Encoding.UTF8, "application/json");
        HttpResponseMessage resp = http.SendAsync(req).GetAwaiter().GetResult();
        string text = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode)
        {
            clientIdRejected = (int)resp.StatusCode == 400
                && text.IndexOf("Client-ID", StringComparison.OrdinalIgnoreCase) >= 0;
            CPH.LogDebug("[ClipRotator] GQL returned " + (int)resp.StatusCode + ": " + text);
            return null;
        }

        JObject parsed = JObject.Parse(text);
        JToken clip = parsed["data"] == null ? null : parsed["data"]["clip"];
        if (clip == null || clip.Type == JTokenType.Null) return null;

        JArray qualities = clip["videoQualities"] as JArray;
        JToken token = clip["playbackAccessToken"];
        if (qualities == null || qualities.Count == 0 || token == null || token.Type == JTokenType.Null)
            return null;

        string sourceUrl = null;
        int best = -1;
        foreach (JToken q in qualities)
        {
            int height;
            if (!int.TryParse((string)q["quality"], out height)) height = 0;
            if (height > best)
            {
                best = height;
                sourceUrl = (string)q["sourceURL"];
            }
        }

        string sig = (string)token["signature"];
        string val = (string)token["value"];
        if (string.IsNullOrEmpty(sourceUrl) || string.IsNullOrEmpty(sig) || string.IsNullOrEmpty(val))
            return null;
        return sourceUrl + "?sig=" + sig + "&token=" + Uri.EscapeDataString(val);
    }

    private string DiscoverGqlClientId(HttpClient http)
    {
        try
        {
            HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://www.twitch.tv/");
            req.Headers.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36");
            HttpResponseMessage resp = http.SendAsync(req).GetAwaiter().GetResult();
            string html = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            Match m = Regex.Match(html, "clientId\\s*[=:]\\s*\"([A-Za-z0-9]{20,40})\"");
            if (m.Success) return m.Groups[1].Value;
        }
        catch (Exception ex)
        {
            CPH.LogDebug("[ClipRotator] client id discovery failed: " + ex.Message);
        }
        return null;
    }

    // ---------- config helpers ----------

    private static double Num(JObject cfg, string key, double fallback, double min, double max)
    {
        JToken t = cfg[key];
        if (t == null || t.Type == JTokenType.Null) return fallback;
        double v;
        if (!double.TryParse(t.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return fallback;
        return Math.Max(min, Math.Min(max, v));
    }

    private static bool Bool(JObject cfg, string key, bool fallback)
    {
        JToken t = cfg[key];
        if (t == null || t.Type == JTokenType.Null) return fallback;
        string s = t.ToString().ToLowerInvariant();
        return s == "true" || s == "1" || s == "yes";
    }

    private static string Str(JObject cfg, string key, string fallback)
    {
        JToken t = cfg[key];
        if (t == null || t.Type == JTokenType.Null) return fallback;
        return t.ToString();
    }
}
