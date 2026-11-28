// The games this PC has joined, read from Roblox's own player logs. Nothing leaves the PC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace SakuraDiscover
{
    public static class History
    {
        static readonly Regex Join = new Regex(@"! Joining game '[0-9a-fA-F-]+' place (\d+)");

        public static string DefaultLogsFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "logs"); }
        }

        public static HashSet<long> PlayedPlaces(string logsFolder)
        {
            var places = new HashSet<long>();
            string[] files;
            try
            {
                if (!Directory.Exists(logsFolder)) return places;
                files = Directory.GetFiles(logsFolder, "*_Player_*.log");
            }
            catch (Exception) { return places; }
            foreach (var file in files)
            {
                if (Path.GetFileName(file).IndexOf("CrashHandler", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                try
                {
                    using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(stream))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            var match = Join.Match(line);
                            if (match.Success) places.Add(long.Parse(match.Groups[1].Value));
                        }
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return places;
        }
    }
}
