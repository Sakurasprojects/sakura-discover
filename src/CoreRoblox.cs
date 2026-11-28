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
}
