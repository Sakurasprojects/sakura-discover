using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SakuraDiscover;

static partial class Tests
{
    static void PlayedHistory()
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, "0.1_20261128T100000Z_Player_AAAA_last.log"),
            "2026-11-28T10:00:00.000Z,1,1,6 [FLog::Output] ! Joining game 'aaaaaaaa-0000-0000-0000-000000000000' place 111 at 10.0.0.1\n" +
            "2026-11-28T10:05:00.000Z,1,1,6 [FLog::Output] ! Joining game 'bbbbbbbb-0000-0000-0000-000000000000' place 222 at 10.0.0.2\n");
        File.WriteAllText(Path.Combine(dir, "0.1_20261128T110000Z_Player_BBBB_last.log"),
            "2026-11-28T11:00:00.000Z,1,1,6 [FLog::Output] ! Joining game 'cccccccc-0000-0000-0000-000000000000' place 222 at 10.0.0.3\n");
        File.WriteAllText(Path.Combine(dir, "0.1_20261128T120000Z_Player_CCCC_CrashHandler_last.log"),
            "2026-11-28T12:00:00.000Z,1,1,6 [FLog::Output] ! Joining game 'dddddddd-0000-0000-0000-000000000000' place 999 at 10.0.0.4\n");
        File.WriteAllText(Path.Combine(dir, "notes.txt"), "place 555");
        var played = History.PlayedPlaces(dir);
        Check(played.SetEquals(new long[] { 111, 222 }), "played: " + string.Join(",", played));
        Check(History.PlayedPlaces(Path.Combine(dir, "missing")).Count == 0, "missing folder");
    }

    class FakeWeb
    {
        public List<string> Calls = new List<string>();
        public bool Fail;
        public string Fetch(string url)
        {
            Calls.Add(url);
            if (Fail) throw new System.Net.WebException("offline");
            if (url.Contains("get-sorts")) return System.Text.RegularExpressions.Regex.Replace(Sample("sorts.json"), "\"nextSortsPageToken\":\\s*\"[^\"]*\"", "\"nextSortsPageToken\": \"page" + Calls.Count + "\"");
            if (url.Contains("omni-search")) return Sample("search.json");
            return "{\"data\":[]}";
        }
    }

    static void ClientCaches()
    {
        var web = new FakeWeb();
        var clock = new DateTime(2026, 11, 28, 12, 0, 0);
        var client = new RobloxClient(web.Fetch, () => clock);
        var first = client.Categories();
        Check(first.Count == 2 && first[0].Games.Count == 3, "categories " + first.Count);
        int calls = web.Calls.Count;
        client.Categories();
        Check(web.Calls.Count == calls, "second load within 5 minutes should use the cache");
        clock = clock.AddMinutes(6);
        client.Categories();
        Check(web.Calls.Count == calls * 2, "after 6 minutes it should fetch again");
        Check(web.Calls.All(u => !u.Contains("&&")), "malformed url");
        client.Search("horror"); client.Search("horror");
        Check(web.Calls.Count(u => u.Contains("omni-search")) == 1 && web.Calls.Any(u => u.Contains("searchQuery=horror")), "search cache");
        client.Search("tower defense");
        Check(web.Calls.Any(u => u.Contains("searchQuery=tower+defense") || u.Contains("searchQuery=tower%20defense")), "query encoding");
    }

    static void ClientPagesStop()
    {
        var web = new FakeWeb();
        new RobloxClient(web.Fetch, () => DateTime.Now).Categories();
        Check(web.Calls.Count == 5, "explore pages fetched: " + web.Calls.Count);
        Check(web.Calls.Skip(1).All(u => u.Contains("sortsPageToken=")), "later pages pass the token");
    }

    static void ClientBatches()
    {
        var web = new FakeWeb();
        var client = new RobloxClient(web.Fetch, () => DateTime.Now);
        var games = Enumerable.Range(1, 120).Select(i => new Game { UniverseId = i, Name = "g" + i }).ToList();
        games[0].Creator = "Known"; games[0].IconUrl = "https://x";
        client.FillDetails(games);
        var detailCalls = web.Calls.Where(u => u.Contains("games.roblox.com")).ToList();
        var iconCalls = web.Calls.Where(u => u.Contains("thumbnails.roblox.com")).ToList();
        Func<string, int> ids = u => u.Substring(u.IndexOf("universeIds=") + 12).Split('&')[0].Split(',').Length;
        Check(detailCalls.Count == 3 && iconCalls.Count == 3, "calls " + detailCalls.Count + "/" + iconCalls.Count);
        Check(detailCalls.Concat(iconCalls).All(u => ids(u) <= 50), "batch too big");
        Check(detailCalls.Sum(ids) == 119, "already-filled game should be skipped: " + detailCalls.Sum(ids));
    }

    static void ClientFailure()
    {
        var web = new FakeWeb { Fail = true };
        var client = new RobloxClient(web.Fetch, () => DateTime.Now);
        Check(client.Categories().Count == 0 && client.Search("x").Count == 0, "should be empty");
        Check(client.LastError == "Couldn't reach Roblox. Try again in a moment.", "error: " + client.LastError);
        web.Fail = false;
        Check(client.Categories().Count == 2 && client.LastError == null, "a failure must not be cached, and success clears the error");
    }
}

static partial class Tests
{
    static void ClientAsksOnce()
    {
        var web = new FakeWeb();
        var client = new RobloxClient(web.Fetch, () => DateTime.Now);
        var games = Enumerable.Range(1, 10).Select(i => new Game { UniverseId = i, Name = "g" + i }).ToList();
        Check(client.FillDetails(games) == 10, "first call should ask about all 10");
        int calls = web.Calls.Count;
        Check(client.FillDetails(games) == 0 && web.Calls.Count == calls, "games Roblox had no details for must not be asked again (endless redraw)");
    }
}
