using System;
using System.IO;
using SakuraDiscover;

static partial class Tests
{
    static void ShortcutIcon()
    {
        var dir = NewDir();
        var target = Path.Combine(dir, "SakuraDiscover.exe");
        File.WriteAllText(target, "x");
        var lnk = Path.Combine(dir, "Sakura Discover.lnk");
        File.WriteAllText(lnk, "stale");
        Shortcuts.Create(lnk, target, dir, "Sakura Discover");
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        var link = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, Activator.CreateInstance(shellType), new object[] { lnk });
        var icon = (string)link.GetType().InvokeMember("IconLocation", System.Reflection.BindingFlags.GetProperty, null, link, null);
        var path = (string)link.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, link, null);
        Check(path == target && icon == target + ",0", "shortcut: " + path + " / " + icon);
    }
}
