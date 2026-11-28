using System;
using System.Collections.Generic;
using System.Linq;
using SakuraDiscover;

static partial class Tests
{
    static Game G(long id, string name, long players, long up, long down, string genre = "Survival")
    {
        return new Game { UniverseId = id, RootPlaceId = id * 10, Name = name, Players = players, UpVotes = up, DownVotes = down, Genre = genre };
    }

    static void Buckets()
    {
        Check(Rank.InBucket(49, PlayerBucket.EmptyIsh) && !Rank.InBucket(50, PlayerBucket.EmptyIsh), "empty-ish");
        Check(Rank.InBucket(50, PlayerBucket.Small) && Rank.InBucket(999, PlayerBucket.Small) && !Rank.InBucket(1000, PlayerBucket.Small), "small");
        Check(Rank.InBucket(1000, PlayerBucket.Busy) && Rank.InBucket(49999, PlayerBucket.Busy) && !Rank.InBucket(50000, PlayerBucket.Busy), "busy");
        Check(Rank.InBucket(50000, PlayerBucket.Huge) && !Rank.InBucket(49999, PlayerBucket.Huge) && Rank.InBucket(0, PlayerBucket.Any), "huge/any");
    }

    static void BlockedWords()
    {
        var s = new Settings(); s.BlockedWords.Add("Brainrot");
        Check(Rank.IsBlocked(G(1, "BRAINROT Tycoon", 1, 1, 0), s) && Rank.IsBlocked(G(2, "Steal a Brainrot", 1, 1, 0), s), "word not blocked");
        Check(!Rank.IsBlocked(G(3, "Brain Rotation", 1, 1, 0), s), "partial word wrongly blocked");
        s.Blocked.Add(3);
        Check(Rank.IsBlocked(G(3, "Brain Rotation", 1, 1, 0), s), "blocked game");
    }

    static List<Game> FourGames()
    {
        return new List<Game> { G(1, "A", 5, 90, 10), G(2, "B", 2000, 70, 30), G(3, "C", 60000, 95, 5), G(4, "D", 300, 0, 0) };
    }

    static string Names(IEnumerable<Game> games) { return string.Join(",", games.Select(g => g.Name)); }

    static void FinderFilters()
    {
        var s = new Settings();
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 0, SortMode.MostPlayers)) == "C,B,D,A", "most players");
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 0, SortMode.FewestPlayers)) == "A,D,B,C", "fewest");
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 0, SortMode.BestRated)) == "C,A,B,D", "best rated");
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 0, SortMode.Roblox)) == "A,B,C,D", "roblox order");
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 80, SortMode.MostPlayers)) == "C,A", "min likes drops unrated D");
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Busy, 0, SortMode.Roblox)) == "B", "busy bucket");
        s.Blocked.Add(3);
        Check(Names(Rank.Finder(FourGames(), s, PlayerBucket.Any, 0, SortMode.Roblox)) == "A,B,D", "blocked hidden");
    }

    static void Score()
    {
        var top = G(1, "x", 999999, 1, 0);
        var s = new Settings { Gems = 0 };
        Check(Math.Abs(Rank.Score(top, s) - 1.0) < 0.001, "popular " + Rank.Score(top, s));
        s.Gems = 1;
        Check(Math.Abs(Rank.Score(top, s) - 0.55) < 0.001, "gems " + Rank.Score(top, s));
    }

    static void ForYouRules()
    {
        var s = new Settings { MinLikes = 0, HideEmpty = true, HidePlayed = true };
        s.LikedGenres.Add("Survival"); s.LikedWords.Add("horror"); s.Dismissed.Add(7);
        var pool = new List<Game>
        {
            G(1, "Survive Island", 100, 8, 2),
            G(2, "Horror Hotel", 100, 8, 2, "Action"),
            G(3, "Racing Fun", 100, 8, 2, "Action"),
            G(4, "Ad Game", 100, 8, 2), G(5, "Tiny World", 5, 8, 2), G(6, "Played Already", 100, 8, 2), G(7, "Dismissed One", 100, 8, 2),
            G(8, "Found By Search", 100, 8, 2, "Search")
        };
        pool[3].Sponsored = true;
        var played = new HashSet<long> { 60 };
        var names = Rank.ForYou(pool, s, played, 1).Select(g => g.Name).OrderBy(n => n).ToList();
        Check(string.Join(",", names) == "Found By Search,Horror Hotel,Survive Island", "kept: " + string.Join(",", names));
        s.LikedGenres.Clear(); s.LikedWords.Clear();
        Check(Rank.ForYou(pool, s, played, 1).Any(g => g.Name == "Racing Fun"), "no liked genres should allow every genre");
    }

    static void ForYouEmpty()
    {
        var s = new Settings { MinLikes = 90 };
        var feed = Rank.ForYou(new List<Game> { G(1, "Meh", 100, 5, 5) }, s, new HashSet<long>(), 1);
        Check(feed.Count == 0, "should be empty");
        Check(Rank.Surprise(feed, new Random(1)) == null, "surprise on nothing should be null");
        Check(Rank.Surprise(new List<Game> { G(9, "Only", 1, 1, 0) }, new Random(1)).Name == "Only", "surprise picks");
    }

    static void RefreshOrder()
    {
        var s = new Settings { MinLikes = 0, HideEmpty = false };
        var pool = Enumerable.Range(1, 20).Select(i => G(i, "Game " + i, 500, 80, 20)).ToList();
        var a = Rank.ForYou(pool, s, new HashSet<long>(), 1);
        var b = Rank.ForYou(pool, s, new HashSet<long>(), 2);
        Check(a.Count == 20 && new HashSet<long>(a.Select(g => g.UniverseId)).SetEquals(b.Select(g => g.UniverseId)), "same games");
        Check(Names(a) != Names(b), "refresh should change the order");
        Check(Names(a) == Names(Rank.ForYou(pool, s, new HashSet<long>(), 1)), "same refresh should give the same order");
    }
}
