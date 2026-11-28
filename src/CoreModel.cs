// Sakura Discover data: games, the user's saved choices, and small shared helpers. No UI here.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace SakuraDiscover
{
    public class Game
    {
        public long UniverseId;
        public long RootPlaceId;
        public string Name;
        public string Creator;
        public string Genre;
        public long Players;
        public long UpVotes;
        public long DownVotes;
        public bool Sponsored;
        public string IconUrl;

        public bool HasRatings { get { return UpVotes + DownVotes > 0; } }
        public double LikeRatio { get { return HasRatings ? (double)UpVotes / (UpVotes + DownVotes) : 0; } }
    }

    public enum PlayerBucket { Any, EmptyIsh, Small, Busy, Huge }

    public enum SortMode { Roblox, MostPlayers, BestRated, FewestPlayers }

    public class Settings
    {
        public List<string> LikedGenres { get; set; }
        public List<string> LikedWords { get; set; }
        public double Gems { get; set; }          // 0 = popular ... 1 = hidden gems
        public int MinLikes { get; set; }         // percent; 0 = any
        public bool HideEmpty { get; set; }
        public bool HidePlayed { get; set; }
        public List<long> Blocked { get; set; }
        public List<long> Dismissed { get; set; }
        public List<string> BlockedWords { get; set; }
        public string Theme { get; set; }
        public bool Petals { get; set; }

        public Settings()
        {
            LikedGenres = new List<string>();
            LikedWords = new List<string>();
            Blocked = new List<long>();
            Dismissed = new List<long>();
            BlockedWords = new List<string>();
            Gems = 0.5;
            MinLikes = 70;
            HideEmpty = true;
            Theme = "SakuraPink";
            Petals = true;
        }

        public static Settings Load(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    var s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(file));
                    if (s != null)
                    {
                        // A file from an older version may lack lists; give them their defaults.
                        if (s.LikedGenres == null) s.LikedGenres = new List<string>();
                        if (s.LikedWords == null) s.LikedWords = new List<string>();
                        if (s.Blocked == null) s.Blocked = new List<long>();
                        if (s.Dismissed == null) s.Dismissed = new List<long>();
                        if (s.BlockedWords == null) s.BlockedWords = new List<string>();
                        if (s.Theme == null) s.Theme = "SakuraPink";
                        return s;
                    }
                }
            }
            catch (Exception)
            {
                try { File.Copy(file, file + ".broken", true); } catch (IOException) { }
            }
            return new Settings();
        }

        public void Save(string file) { SafeFile.WriteText(file, new JavaScriptSerializer().Serialize(this)); }
    }

    public static class AppPaths
    {
        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SakuraDiscover");
        public static string SettingsFile { get { return Path.Combine(DataDir, "settings.json"); } }
    }

    public static class SafeFile
    {
        public static void WriteText(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp = file + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp, file);
        }
    }
}
