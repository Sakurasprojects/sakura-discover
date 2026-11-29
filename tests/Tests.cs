using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SakuraDiscover;

// Runs the pure logic against saved data; never touches the network or the real Roblox.
static partial class Tests
{
    static int failed;
    static string root;

    [STAThread]
    static int Main()
    {
        root = Path.Combine(Path.GetTempPath(), "discover-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Run("settings defaults", SettingsDefaults);
            Run("settings round trip", SettingsRoundTrip);
            Run("like ratio", LikeRatio);
            Run("sorts parse", SortsParse);
            Run("search parse", SearchParse);
            Run("details and icons apply", DetailsAndIcons);
            Run("bad replies", BadReplies);
            Run("buckets", Buckets);
            Run("blocked words", BlockedWords);
            Run("finder filters and sorts", FinderFilters);
            Run("score", Score);
            Run("for you rules", ForYouRules);
            Run("for you empty", ForYouEmpty);
            Run("refresh changes order but not membership", RefreshOrder);
            Run("played history", PlayedHistory);
            Run("client caches", ClientCaches);
            Run("client pages stop", ClientPagesStop);
            Run("client batches", ClientBatches);
            Run("client survives failure", ClientFailure);
            Run("player formatting", PlayerFormatting);
            Run("shortcut names the icon", ShortcutIcon);
            Run("swipe next and previous", SwipeMoves);
            Run("swipe remove", SwipeRemove);
            Run("swipe re-rank keeps the current game", SwipeReplaceKeepsPlace);
            Run("saved games", SavedGames);
            Run("client asks about each game once", ClientAsksOnce);
            Run("swipe remove a specific game", SwipeRemoveById);
        }
        finally { try { Directory.Delete(root, true); } catch { } }
        Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        return failed == 0 ? 0 : 1;
    }

    static void Run(string name, Action test)
    {
        try { test(); Console.WriteLine("pass  " + name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL  " + name + " : " + e.Message); }
    }

    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }
    static string NewDir() { var d = Path.Combine(root, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    static void SettingsDefaults()
    {
        var s = new Settings();
        Check(s.Gems == 0.5 && s.MinLikes == 70 && s.HideEmpty && !s.HidePlayed && s.Theme == "Midnight" && s.Petals && s.LikedGenres.Count == 0, "defaults");
        var dir = NewDir();
        Check(Settings.Load(Path.Combine(dir, "none.json")).MinLikes == 70, "missing file");
        File.WriteAllText(Path.Combine(dir, "bad.json"), "{{{");
        Check(Settings.Load(Path.Combine(dir, "bad.json")).Theme == "Midnight", "corrupt file");
    }

    static void SettingsRoundTrip()
    {
        var file = Path.Combine(NewDir(), "settings.json");
        var s = new Settings();
        s.LikedGenres.Add("Survival"); s.LikedWords.Add("horror"); s.Blocked.Add(42); s.BlockedWords.Add("brainrot"); s.Gems = 0.8;
        s.Save(file);
        var r = Settings.Load(file);
        Check(r.LikedGenres.SequenceEqual(new[] { "Survival" }) && r.LikedWords.SequenceEqual(new[] { "horror" }) && r.Blocked.SequenceEqual(new long[] { 42 })
            && r.BlockedWords.SequenceEqual(new[] { "brainrot" }) && r.Gems == 0.8, "values lost");
        File.WriteAllText(file, "{\"Theme\":\"Dark\"}");
        var old = Settings.Load(file);
        Check(old.Theme == "Dark" && old.Dismissed != null && old.LikedWords != null && old.MinLikes == 70, "missing fields should default");
    }

    static void LikeRatio()
    {
        Check(Math.Abs(new Game { UpVotes = 90, DownVotes = 10 }.LikeRatio - 0.9) < 1e-9, "ratio");
        Check(new Game().LikeRatio == 0 && !new Game().HasRatings && new Game { UpVotes = 1 }.HasRatings, "no ratings");
    }
}
