// Reading Roblox's public game listings. Every Roblox detail lives in this file, so a change on Roblox's side is fixed here.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace SakuraDiscover
{
    public class Category
    {
        public string Id;
        public string Name;
        public List<Game> Games = new List<Game>();
    }

    public static class RobloxParse
    {
        static Dictionary<string, object> Object(string json)
        {
            try
            {
                var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                return serializer.Deserialize<Dictionary<string, object>>(json);
            }
            catch (Exception) { return null; }
        }

        static IList List(Dictionary<string, object> obj, string key)
        {
            object value;
            return obj != null && obj.TryGetValue(key, out value) ? value as IList : null;
        }

        static string Text(Dictionary<string, object> obj, string key)
        {
            object value;
            if (obj == null || !obj.TryGetValue(key, out value)) return null;
            var text = value as string;
            return string.IsNullOrEmpty(text) ? null : text;
        }

        static long Number(Dictionary<string, object> obj, string key)
        {
            object value;
            if (obj == null || !obj.TryGetValue(key, out value) || value == null) return 0;
            try { return Convert.ToInt64(value); } catch (Exception) { return 0; }
        }

        static bool Flag(Dictionary<string, object> obj, string key)
        {
            object value;
            return obj != null && obj.TryGetValue(key, out value) && value is bool && (bool)value;
        }

        static Game ToGame(Dictionary<string, object> g)
        {
            return new Game
            {
                UniverseId = Number(g, "universeId"),
                RootPlaceId = Number(g, "rootPlaceId"),
                Name = Text(g, "name"),
                Creator = Text(g, "creatorName"),
                Genre = Text(g, "genreL1"),
                Players = Number(g, "playerCount"),
                UpVotes = Number(g, "totalUpVotes"),
                DownVotes = Number(g, "totalDownVotes"),
                Sponsored = Flag(g, "isSponsored")
            };
        }

        static IEnumerable<Dictionary<string, object>> Objects(IList list)
        {
            return list == null ? Enumerable.Empty<Dictionary<string, object>>() : list.OfType<Dictionary<string, object>>();
        }

        // Roblox's home-page categories ("Top Trending", "Trending in Survival", ...).
        public static List<Category> Sorts(string json, out string nextToken)
        {
            var reply = Object(json);
            nextToken = Text(reply, "nextSortsPageToken");
            var categories = new List<Category>();
            foreach (var sort in Objects(List(reply, "sorts")))
            {
                if (Text(sort, "contentType") != "Games") continue;
                var category = new Category { Id = Text(sort, "sortId"), Name = Text(sort, "sortDisplayName") ?? Text(sort, "sortId") };
                category.Games.AddRange(Objects(List(sort, "games")).Select(ToGame).Where(g => g.UniverseId != 0 && g.Name != null));
                categories.Add(category);
            }
            return categories;
        }

        public static List<Game> Search(string json)
        {
            var games = new List<Game>();
            foreach (var group in Objects(List(Object(json), "searchResults")))
            {
                if (Text(group, "contentGroupType") != "Game") continue;
                games.AddRange(Objects(List(group, "contents")).Select(ToGame).Where(g => g.UniverseId != 0 && g.Name != null));
            }
            return games;
        }

        public static void ApplyDetails(string json, IDictionary<long, Game> byUniverse)
        {
            foreach (var item in Objects(List(Object(json), "data")))
            {
                Game game;
                if (!byUniverse.TryGetValue(Number(item, "id"), out game)) continue;
                object creator;
                if (item.TryGetValue("creator", out creator) && creator is Dictionary<string, object>)
                    game.Creator = Text((Dictionary<string, object>)creator, "name") ?? game.Creator;
                if (game.Genre == null) game.Genre = Text(item, "genre_l1");
            }
        }

        public static void ApplyIcons(string json, IDictionary<long, Game> byUniverse)
        {
            foreach (var item in Objects(List(Object(json), "data")))
            {
                Game game;
                if (byUniverse.TryGetValue(Number(item, "targetId"), out game)) game.IconUrl = Text(item, "imageUrl") ?? game.IconUrl;
            }
        }

        public static List<Game> Unique(IEnumerable<Game> games)
        {
            var seen = new HashSet<long>();
            return games.Where(g => seen.Add(g.UniverseId)).ToList();
        }
    }

    // Fetches Roblox listings politely: cached for 5 minutes, batched, a bounded number of pages, never in a loop.
    public class RobloxClient
    {
        public const string OfflineMessage = "Couldn't reach Roblox. Try again in a moment.";
        const int MaxExplorePages = 5;
        const int BatchSize = 50;
        static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(5);

        readonly Func<string, string> fetch;
        readonly Func<DateTime> now;
        readonly string session = Guid.NewGuid().ToString();
        readonly Dictionary<string, KeyValuePair<DateTime, string>> cache = new Dictionary<string, KeyValuePair<DateTime, string>>();
        readonly object gate = new object();

        public string LastError { get; private set; }

        public RobloxClient(Func<string, string> fetch, Func<DateTime> now) { this.fetch = fetch; this.now = now; }

        class TimedWebClient : System.Net.WebClient
        {
            protected override System.Net.WebRequest GetWebRequest(Uri address)
            {
                var request = base.GetWebRequest(address);
                request.Timeout = 8000;
                return request;
            }
        }

        public static RobloxClient Web()
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            return new RobloxClient(url =>
            {
                using (var web = new TimedWebClient { Encoding = System.Text.Encoding.UTF8 })
                {
                    web.Headers[System.Net.HttpRequestHeader.UserAgent] = "SakuraDiscover";
                    return web.DownloadString(url);
                }
            }, () => DateTime.UtcNow);
        }

        // Returns null when Roblox can't be reached. A failed reply is never cached.
        string Get(string url)
        {
            var key = System.Text.RegularExpressions.Regex.Replace(url, "sessionId=[^&]*&?", "");
            lock (gate)
            {
                KeyValuePair<DateTime, string> hit;
                if (cache.TryGetValue(key, out hit) && now() - hit.Key < CacheTime) return hit.Value;
            }
            try
            {
                var body = fetch(url);
                lock (gate) cache[key] = new KeyValuePair<DateTime, string>(now(), body);
                LastError = null;
                return body;
            }
            catch (System.Net.WebException) { LastError = OfflineMessage; return null; }
            catch (InvalidOperationException) { LastError = OfflineMessage; return null; }
        }

        public List<Category> Categories()
        {
            var categories = new List<Category>();
            string token = null;
            for (int page = 0; page < MaxExplorePages; page++)
            {
                var url = "https://apis.roblox.com/explore-api/v1/get-sorts?sessionId=" + session + (token == null ? "" : "&sortsPageToken=" + Uri.EscapeDataString(token));
                var body = Get(url);
                if (body == null) break;
                string next;
                foreach (var category in RobloxParse.Sorts(body, out next))
                    if (!categories.Any(c => c.Id == category.Id)) categories.Add(category);
                if (string.IsNullOrEmpty(next)) break;
                token = next;
            }
            return categories;
        }

        public List<Game> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return new List<Game>();
            var body = Get("https://apis.roblox.com/search-api/omni-search?searchQuery=" + Uri.EscapeDataString(query.Trim()) + "&sessionId=" + session + "&pageType=all");
            return body == null ? new List<Game>() : RobloxParse.Search(body);
        }

        // Games Roblox has already answered for. Some never get a creator or picture, and asking again would loop.
        readonly HashSet<long> asked = new HashSet<long>();

        // Adds creators and pictures to games that don't have them yet. Returns how many games it asked Roblox about.
        public int FillDetails(IList<Game> games)
        {
            List<Game> missing;
            lock (gate) missing = RobloxParse.Unique(games.Where(g => (g.Creator == null || g.IconUrl == null) && !asked.Contains(g.UniverseId))).ToList();
            for (int i = 0; i < missing.Count; i += BatchSize)
            {
                var batch = missing.Skip(i).Take(BatchSize).ToList();
                var ids = string.Join(",", batch.Select(g => g.UniverseId));
                var byId = batch.ToDictionary(g => g.UniverseId);
                var details = Get("https://games.roblox.com/v1/games?universeIds=" + ids);
                if (details != null) RobloxParse.ApplyDetails(details, byId);
                var icons = Get("https://thumbnails.roblox.com/v1/games/icons?universeIds=" + ids + "&returnPolicy=PlaceHolder&size=256x256&format=Png&isCircular=false");
                if (icons != null) RobloxParse.ApplyIcons(icons, byId);
                // Only a real answer counts; if Roblox was unreachable, these games can be asked about later.
                if (details != null && icons != null) lock (gate) foreach (var g in batch) asked.Add(g.UniverseId);
            }
            return missing.Count;
        }
    }
}
