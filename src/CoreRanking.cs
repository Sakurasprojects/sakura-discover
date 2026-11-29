// Filtering, blocking and the For You ranking. Pure logic: the same input always gives the same answer.
using System;
using System.Collections.Generic;
using System.Linq;

namespace SakuraDiscover
{
    public static class Rank
    {
        public static bool InBucket(long players, PlayerBucket bucket)
        {
            switch (bucket)
            {
                case PlayerBucket.EmptyIsh: return players < 50;
                case PlayerBucket.Small: return players >= 50 && players < 1000;
                case PlayerBucket.Busy: return players >= 1000 && players < 50000;
                case PlayerBucket.Huge: return players >= 50000;
                default: return true;
            }
        }

        static bool Contains(string name, string word)
        {
            return name != null && !string.IsNullOrEmpty(word) && name.IndexOf(word.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsBlocked(Game g, Settings s)
        {
            return s.Blocked.Contains(g.UniverseId) || s.BlockedWords.Any(w => Contains(g.Name, w));
        }

        // minLikes == 0 means "Any": unrated games stay. Otherwise the like percentage must reach it.
        static bool LikesOk(Game g, int minLikes) { return minLikes <= 0 || g.LikeRatio * 100 >= minLikes - 1e-9; }

        public static List<Game> Finder(IEnumerable<Game> games, Settings s, PlayerBucket bucket, int minLikes, SortMode sort)
        {
            var kept = RobloxParse.Unique(games).Where(g => !IsBlocked(g, s) && InBucket(g.Players, bucket) && LikesOk(g, minLikes)).ToList();
            switch (sort)
            {
                case SortMode.MostPlayers: return kept.OrderByDescending(g => g.Players).ToList();
                case SortMode.FewestPlayers: return kept.OrderBy(g => g.Players).ToList();
                case SortMode.BestRated: return kept.OrderByDescending(g => g.LikeRatio).ToList();
                default: return kept;
            }
        }

        // Likes count for 55%. The rest rewards popularity, or rarity as the slider moves toward hidden gems.
        public static double Score(Game g, Settings s)
        {
            var pop = Math.Max(0, Math.Min(1, Math.Log10(g.Players + 1) / 6));
            var fit = (1 - s.Gems) * pop + s.Gems * (1 - pop);
            return 0.55 * g.LikeRatio + 0.45 * fit;
        }

        // A small, repeatable shuffle so Refresh shows a new mix without losing the ranking.
        static double Jitter(long universeId, int refresh)
        {
            unchecked
            {
                ulong h = (ulong)universeId * 11400714819323198485UL;
                h ^= (ulong)(refresh + 1) * 14029467366897019727UL;
                h ^= h >> 29;
                h *= 1609587929392839161UL;
                h ^= h >> 32;
                return (h % 1000) / 1000.0 * 0.06;
            }
        }

        public static List<Game> ForYou(IEnumerable<Game> pool, Settings s, ISet<long> playedPlaces, int refresh)
        {
            var liked = new HashSet<string>(s.LikedGenres, StringComparer.OrdinalIgnoreCase);
            return RobloxParse.Unique(pool)
                .Where(g => !IsBlocked(g, s) && !s.Dismissed.Contains(g.UniverseId) && !g.Sponsored)
                .Where(g => !s.HideEmpty || g.Players >= 10)
                .Where(g => LikesOk(g, s.MinLikes))
                .Where(g => !s.HidePlayed || playedPlaces == null || !playedPlaces.Contains(g.RootPlaceId))
                .Where(g => liked.Count == 0
                    || (g.Genre != null && liked.Contains(g.Genre))
                    || (g.Genre == "Search" && s.LikedWords.Count > 0)
                    || s.LikedWords.Any(w => Contains(g.Name, w)))
                .OrderByDescending(g => Score(g, s) + Jitter(g.UniverseId, refresh))
                .ToList();
        }

        public static Game Surprise(IList<Game> candidates, Random random)
        {
            return candidates == null || candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
        }
    }
}

namespace SakuraDiscover
{
    // The For You feed as a deck: one current game, next/previous, and removal that keeps your place.
    public class SwipeQueue
    {
        List<Game> games;
        int index;

        public SwipeQueue(List<Game> games) { this.games = games ?? new List<Game>(); }

        public int Count { get { return games.Count; } }
        public int Index { get { return index; } }
        public Game Current { get { return games.Count == 0 ? null : games[index]; } }
        public string Position { get { return games.Count == 0 ? "0 / 0" : (index + 1) + " / " + games.Count; } }

        // A look at any game in the feed without moving; null when out of range.
        public Game At(int i) { return i >= 0 && i < games.Count ? games[i] : null; }

        public bool Next()
        {
            if (index + 1 >= games.Count) return false;
            index++;
            return true;
        }

        public bool Previous()
        {
            if (index == 0) return false;
            index--;
            return true;
        }

        // The next game slides in; removing the last game shows the one before it.
        public void RemoveCurrent()
        {
            if (games.Count == 0) return;
            games.RemoveAt(index);
            if (index >= games.Count) index = Math.Max(0, games.Count - 1);
        }

        // Removes one specific game. The game on screen stays put unless it is the one removed.
        public void Remove(long universeId)
        {
            var at = games.FindIndex(g => g.UniverseId == universeId);
            if (at < 0) return;
            games.RemoveAt(at);
            if (at < index) index--;
            if (index >= games.Count) index = Math.Max(0, games.Count - 1);
        }

        // After re-ranking, the game on screen stays on screen when it's still in the feed.
        public void Replace(List<Game> ranked)
        {
            var current = Current;
            games = ranked ?? new List<Game>();
            index = 0;
            if (current == null) return;
            var at = games.FindIndex(g => g.UniverseId == current.UniverseId);
            if (at >= 0) index = at;
        }
    }
}
