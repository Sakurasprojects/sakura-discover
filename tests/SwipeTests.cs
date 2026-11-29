using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SakuraDiscover;

static partial class Tests
{
    static List<Game> Five() { return Enumerable.Range(1, 5).Select(i => new Game { UniverseId = i, RootPlaceId = i * 10, Name = "G" + i }).ToList(); }

    static void SwipeMoves()
    {
        var q = new SwipeQueue(Five());
        Check(q.Current.Name == "G1" && q.Index == 0 && q.Count == 5, "start");
        Check(!q.Previous() && q.Current.Name == "G1", "can't go before the first");
        Check(q.Next() && q.Next() && q.Current.Name == "G3", "next");
        Check(q.Previous() && q.Current.Name == "G2", "previous");
        while (q.Next()) { }
        Check(q.Current.Name == "G5" && !q.Next(), "can't go past the last");
        Check(q.Position == "5 / 5", "position " + q.Position);
        Check(q.At(0).Name == "G1" && q.At(4).Name == "G5" && q.At(5) == null && q.At(-1) == null, "peek ahead");
    }

    static void SwipeRemove()
    {
        var q = new SwipeQueue(Five());
        q.Next();                       // on G2
        q.RemoveCurrent();
        Check(q.Current.Name == "G3" && q.Count == 4, "removing shows the next game");
        while (q.Next()) { }
        q.RemoveCurrent();              // removed the last one (G5)
        Check(q.Current.Name == "G4" && q.Count == 3, "removing the last shows the one before");
        var empty = new SwipeQueue(new List<Game>());
        Check(empty.Current == null && !empty.Next() && empty.Position == "0 / 0", "empty queue");
        empty.RemoveCurrent();
        var one = new SwipeQueue(Five().Take(1).ToList());
        one.RemoveCurrent();
        Check(one.Current == null && one.Count == 0, "removing the only game");
    }

    static void SwipeReplaceKeepsPlace()
    {
        var q = new SwipeQueue(Five());
        q.Next(); q.Next();             // on G3
        q.Replace(Five().AsEnumerable().Reverse().ToList());   // new order G5..G1
        Check(q.Current.Name == "G3", "the current game should stay on screen after re-ranking: " + q.Current.Name);
        q.Replace(Five().Where(g => g.Name != "G3").ToList());
        Check(q.Current != null && q.Index == 0, "if the current game is gone, start from the top");
    }

    static void SavedGames()
    {
        var s = new Settings();
        var g = new Game { UniverseId = 7, RootPlaceId = 70, Name = "Tumble", Creator = "Wubba", IconUrl = "https://x/i.png", Players = 5 };
        Check(s.ToggleSaved(g) && s.IsSaved(7), "save");
        var file = Path.Combine(NewDir(), "s.json");
        s.Save(file);
        var r = Settings.Load(file);
        Check(r.IsSaved(7) && r.Saved[0].Name == "Tumble" && r.Saved[0].RootPlaceId == 70 && r.Saved[0].IconUrl == "https://x/i.png", "saved survives restart");
        Check(!r.ToggleSaved(g) && !r.IsSaved(7), "unsave");
        Check(new Settings().Theme == "Midnight", "default theme");
    }
}

static partial class Tests
{
    static void SwipeRemoveById()
    {
        var q = new SwipeQueue(Five());
        q.Next(); q.Next();                 // on G3
        q.Remove(1);                        // a game before the current one (G1)
        Check(q.Current.Name == "G3" && q.Position == "2 / 4", "removing an earlier game keeps G3 on screen: " + q.Current.Name + " " + q.Position);
        q.Remove(5);                        // a game after it
        Check(q.Current.Name == "G3" && q.Count == 3, "removing a later game keeps G3");
        q.Remove(3);                        // the current game itself
        Check(q.Current.Name == "G4", "removing the current game shows the next: " + q.Current.Name);
        q.Remove(999);
        Check(q.Count == 2, "unknown id changes nothing");
    }
}
