using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SakuraDiscover;

static partial class Tests
{
    static string Sample(string name) { return File.ReadAllText(Path.Combine("samples", name)); }

    static void SortsParse()
    {
        string next;
        var cats = RobloxParse.Sorts(Sample("sorts.json"), out next);
        Check(cats.Count == 2 && cats.All(c => c.Games.Count == 3), "two game categories of 3");
        Check(cats[0].Id == "top-trending" && cats[0].Name == "Top Trending" && cats[1].Name == "Up-and-Coming", "names");
        var g = cats[0].Games[0];
        Check(g.UniverseId == 10773971368 && g.RootPlaceId == 129516203408961 && g.Name == "[💈] Barber Empire " && g.Players == 45594
            && g.UpVotes == 3227 && g.DownVotes == 1278 && g.Genre == "Simulation" && !g.Sponsored, "fields");
        Check(!string.IsNullOrEmpty(next), "next page token");
        Check(RobloxParse.Unique(cats.SelectMany(c => c.Games)).Count == 5, "same game in two categories should appear once");
    }

    static void SearchParse()
    {
        var games = RobloxParse.Search(Sample("search.json"));
        Check(games.Count == 4, "count " + games.Count);
        Check(games[0].UniverseId == 3472976893 && games[0].Creator == null, "empty creator should be unknown");
        var fresh = games[3];
        Check(fresh.Name == "Brand New Horror Game" && fresh.Creator == "Someone New" && !fresh.HasRatings, "invented game");
    }

    static void DetailsAndIcons()
    {
        var games = RobloxParse.Search(Sample("search.json")).Take(3).ToList();
        var byId = games.ToDictionary(g => g.UniverseId);
        RobloxParse.ApplyDetails(Sample("games.json"), byId);
        RobloxParse.ApplyIcons(Sample("icons.json"), byId);
        Check(games.All(g => !string.IsNullOrEmpty(g.Creator)), "creators: " + string.Join(",", games.Select(g => g.Creator)));
        Check(games.All(g => g.IconUrl != null && g.IconUrl.StartsWith("https://")), "icons");
    }

    static void BadReplies()
    {
        string next;
        Check(RobloxParse.Sorts("nonsense", out next).Count == 0 && next == null, "sorts junk");
        Check(RobloxParse.Search("{}").Count == 0 && RobloxParse.Search("<html>").Count == 0, "search junk");
        var byId = new Dictionary<long, Game>();
        RobloxParse.ApplyDetails("oops", byId); RobloxParse.ApplyIcons("{\"data\":5}", byId);
    }
}
