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
        public List<Game> Saved { get; set; }   // games you hearted, kept with enough detail to show offline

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
            Theme = "Midnight";
            Saved = new List<Game>();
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
                        if (s.Theme == null) s.Theme = "Midnight";
                        if (s.Saved == null) s.Saved = new List<Game>();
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

        public bool IsSaved(long universeId) { return Saved.Exists(g => g.UniverseId == universeId); }

        // Returns true when the game is now saved, false when it was removed.
        public bool ToggleSaved(Game g)
        {
            if (IsSaved(g.UniverseId)) { Saved.RemoveAll(x => x.UniverseId == g.UniverseId); return false; }
            Saved.Insert(0, new Game { UniverseId = g.UniverseId, RootPlaceId = g.RootPlaceId, Name = g.Name, Creator = g.Creator, Genre = g.Genre, IconUrl = g.IconUrl, Players = g.Players, UpVotes = g.UpVotes, DownVotes = g.DownVotes });
            return true;
        }
    }

    public static class AppPaths
    {
        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SakuraDiscover");
        public static string SettingsFile { get { return Path.Combine(DataDir, "settings.json"); } }
    }

    public static class Fmt
    {
        // 999 -> "999", 1234 -> "1.2k", 1200000 -> "1.2M".
        public static string Players(long n)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            if (n < 1000) return n.ToString(c);
            if (n < 1000000) return Math.Round(n / 1000.0, 1).ToString("0.#", c) + "k";
            return Math.Round(n / 1000000.0, 1).ToString("0.#", c) + "M";
        }
    }

    public static class Shortcuts
    {
        // Names the icon explicitly and recreates the file, so the Start menu shows the blossom, not a blank cached icon.
        public static void Create(string file, string target, string workingDir, string description)
        {
            if (File.Exists(file)) File.Delete(file);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var set = System.Reflection.BindingFlags.SetProperty;
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            var link = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, Activator.CreateInstance(shellType), new object[] { file });
            var type = link.GetType();
            type.InvokeMember("TargetPath", set, null, link, new object[] { target });
            type.InvokeMember("WorkingDirectory", set, null, link, new object[] { workingDir });
            type.InvokeMember("Description", set, null, link, new object[] { description });
            type.InvokeMember("IconLocation", set, null, link, new object[] { target + ",0" });
            type.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, link, null);
        }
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
