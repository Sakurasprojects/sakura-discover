<h1 align="center">🌸 Sakura Discover</h1>

<p align="center">A For You page for Roblox that <b>you</b> control. Swipe through games one at a time, tune what shows up, and find hidden gems.</p>

## Features

- **Swipe feed:** For You shows one game at a time, big, with its picture glowing behind it. Scroll or press ↑ ↓ to move. **✕** means not for me, **♥** saves the game, and **▶ Play** opens it in Roblox.
- **✨ Tune your feed:**
  - pick the genres you like;
  - add words you like, such as *horror* or *tycoon*;
  - slide between **Popular** and **Hidden gems**;
  - set a minimum like rating;
  - hide nearly-empty games or games you've already played.
- **Finder:** search every Roblox game, browse Roblox's own categories, filter by players and likes, and sort by most players, best rated or fewest players. **🎲 Surprise me** picks a random game that matches your filters.
- **Saved:** every game you ♥, ready to play later.
- **Blocked:** block games or whole words, like "brainrot", so they never show up.
- **Three themes:** Midnight, Dawn and Sakura, with soft glows and falling petals.

## Your account stays yours

Sakura Discover only reads Roblox's **public** game listings. It never asks for your Roblox login or cookie, and your choices are stored on your PC in `%LOCALAPPDATA%\SakuraDiscover`. To know which games you've played, it reads Roblox's own log files on your PC.

## Download

Get `SakuraDiscover.exe` from the [latest release](../../releases/latest) and run it. Go to **⚙ Settings → Add to Start menu and desktop** to install it for your Windows account.

Windows may warn that the app is from an unknown publisher, because it isn't code-signed. Click **More info → Run anyway**.

It needs Windows 10 or 11. **▶ Play** opens games through Roblox, so Roblox must be installed. It works great alongside [Sakura Launcher](https://github.com/Sakurasprojects/sakura-launcher).

## Building from source

No downloads needed. The C# compiler that ships with Windows (.NET Framework 4.8) builds everything:

```powershell
.\test.ps1    # runs the automated tests
.\build.ps1   # builds build\SakuraDiscover.exe
```

`build\SakuraDiscover.exe --sandbox <folder>` runs it in test mode, using saved Roblox replies instead of the internet.

| File | What's in it |
|---|---|
| `src/CoreModel.cs` | Games, your saved choices, small helpers |
| `src/CoreRoblox.cs` | Reading Roblox's listings, fetching with caching and batching |
| `src/CoreRanking.cs` | Filters, blocking, the For You ranking, the swipe queue |
| `src/CoreHistory.cs` | Games you've played, from Roblox's logs |
| `src/App.cs`, `src/Pages.cs`, `src/Cards.cs`, `src/Theme.cs` | The window, pages, game cards and look |
| `tests/` | Automated tests and saved Roblox replies |

Sakura Discover is an independent project. It isn't affiliated with Roblox Corporation.
