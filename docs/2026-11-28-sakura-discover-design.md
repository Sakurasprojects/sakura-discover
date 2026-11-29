# Sakura Discover: design

## Intent
Roblox's home page keeps showing the same popular games, and you can't steer it. Sakura Discover is a separate Sakura app that gives you that choice back:
- **Finder** helps you search and filter games your way.
- **For You** builds a home feed you control, instead of Roblox's algorithm.

It's part of the Sakura family, with the same look and style as Sakura Launcher.

## The window
It has the launcher's style: blossom logo, falling petals, the sidebar, rounded cards and pink accents.

```
+-----------------------------------------------------------+
|  🌸 Sakura Discover                                  - □ x |
+-----------+-----------------------------------------------+
| For You   |  [ search games...            ] [Surprise me] |
| Finder    |  Players: Any v   Likes: 70%+ v   Sort: Best v |
| Blocked   |  +--------+ +--------+ +--------+ +--------+  |
| Settings  |  | icon   | | icon   | | icon   | | icon   |  |
|           |  | Name   | | Name   | | Name   | | Name   |  |
|           |  | 2.1k ● | | 340 ●  | | 12k ●  | | 88 ●   |  |
|           |  | 92% 👍 | | 88% 👍 | | 95% 👍 | | 81% 👍 |  |
|           |  | [Play] | | [Play] | | [Play] | | [Play] |  |
+-----------+-----------------------------------------------+
```

Each game card shows its picture, name, creator, players online right now and like percentage. It has buttons to **Play**, open the **Game page**, and **Not interested** or **Block**.

## For You
- **Your setup:**
  - genres you like, picked from chips such as Obby, Horror, Roleplay, Simulator, Shooter, Tycoon, Puzzle, Sports and Survival;
  - a **Popular ↔ Hidden gems** slider;
  - a minimum like rating;
  - **Hide nearly-empty games**, which hides games with fewer than about 10 players;
  - **Hide games I've already played**, which reads which games you've joined from Roblox's own logs on your PC.
- **The feed:** a scrolling grid of games from your genres, ranked by your slider and rating, without blocked or dismissed games. **Refresh** fetches a new mix.
- **Not interested** hides that game from For You. **Block** hides it everywhere.
- **Blocked words:** hide any game whose name contains a word you're tired of, for example "brainrot" or "tycoon". You manage these on the **Blocked** page.

## Finder
- A **search** box that uses Roblox's own game search.
- **Browse** pills for Roblox's own categories, such as Popular, Top Rated and Up-and-coming, from the same listings Roblox's home page uses.
- **Filters:**
  - **Players:** any, empty-ish (under 50), small (50 to 1k), busy (1k to 50k) or huge (50k+).
  - **Minimum likes:** any, 60%, 70%, 80% or 90%.
  - **Sort:** most players, best rated, fewest players (hidden gems) or Roblox's order.
- **Surprise me:** picks one random game that matches your filters, shown big with a Play button.
- Blocked games and words are hidden here too.

## Blocked and Settings
- **Blocked:** your blocked games, which you can unblock, and your blocked words, which you can add or remove.
- **Settings:**
  - Dark, Light or Sakura Pink theme;
  - petals on or off;
  - **Add to Start menu and desktop**, like the launcher;
  - **Clear dismissed games**.

## How it works
- **Game data:** it comes from Roblox's public web listings, which need no login. I tested these on November 28, 2026, and all of them worked without logging in:
  - explore categories (`apis.roblox.com/explore-api/v1/get-sorts`);
  - search (`apis.roblox.com/search-api/omni-search`), which already includes player counts and like or dislike totals;
  - game details, likes and icons (`games.roblox.com`, `thumbnails.roblox.com`).
- **Play:** it opens `roblox://experiences/start?placeId=…`. This uses whatever opens Roblox links on that PC, which is Sakura Launcher if its website-link option is on.
- **Genres:** genre feeds are built from Roblox's category listings where they match, plus Roblox search for the genre's name. The builder checks which works best (see below).
- **Your data stays local:** settings, liked genres, blocked items and dismissed games are in `%LOCALAPPDATA%\SakuraDiscover\settings.json`. Pictures are cached in memory. There's no account and no login.
- **Being polite to Roblox:** games are looked up in batches, results are cached for a few minutes, and Sakura never re-requests in a loop. If Roblox can't be reached or changes its listings, a friendly message appears, and the rest of the app keeps working.

## Goals
- Find a game that fits your mood in a few clicks.
- A For You page that reflects your choices and visibly changes when you change them.
- The same Sakura look, as a small `.exe` with no installs.

## Not included
- Logging in, your Roblox friends, avatar or real account recommendations.
- Changing Roblox's own home page.
- Server browsing.
- Running in the background or starting with Windows.

## Must never happen
- Asking for or touching the user's Roblox login or cookie.
- Hammering Roblox's servers.
- Sending the user's data anywhere except Roblox's public game listings.

## Constraints
- Windows only. Built with the C# compiler included with Windows (C# 5, .NET Framework 4.8, WPF), like the launcher.
- Roblox's web listings are unofficial and can change, so the code that reads them is kept in one place so it's easy to fix.
- Code and data are separate. Ranking, filtering and blocking are pure logic with automated tests. Network replies are tested with saved sample replies.

## Approaches
| | Approach | Trade-off |
|---|---|---|
| **Chosen** | WPF desktop app, like Sakura Launcher | Matches the family and needs no server. It can launch Roblox and read local logs |
| Web page | Hosted page | Browsers can't read Roblox's listings directly, so it would need a server in the middle |
| Tab in Sakura Launcher | Add to the existing app | You wanted a separate tool |

You chose the desktop app. You picked "A: your own For You page" over changing Roblox's real home page.

## Calls I made (check these)
- **One app, two tabs:** one app called **Sakura Discover** with For You and Finder tabs, instead of two apps.
- **Genre list:** the genre chips listed above. I'll adjust the names to match Roblox's own labels.
- **"Nearly empty":** this means fewer than about 10 players.
- **Location:** it lives in the `sakura-discover` folder as its own project, and later its own GitHub repo, `Sakurasprojects/sakura-discover`.

## Left to the builder
- Which Roblox listing best supplies each genre feed. Check what the explore categories return before falling back to search.
- Exact card size, grid spacing and how many games load per page.
- Code structure, reusing the launcher's theme code by copying it into this project.

## Revision (Nov 29): its own look, with a swipe feed
You asked for a look that isn't a copy of Sakura Launcher, and picked the swipe feed. This replaces "The window" and the For You layout above. The features and rules stay the same.

- **Look:** a midnight background with soft lavender and pink glows. The accent is a **pink → lavender gradient**, and the main font is Segoe UI Variable. There's **no sidebar**: a floating **pill bar** at the top holds For You · Finder · Saved · Blocked · ⚙. The themes are **Midnight** (default), **Dawn** (light) and **Sakura** (pink).
- **For You is a swipe feed:** one game at a time, big.
  - The game's picture sits large in the middle, with a blurred, enlarged copy of it filling the background. The background crossfades as you move between games.
  - It shows the name, creator and stat pills for players, likes and genre.
  - The buttons are **✕** (not for me, then the next game), **▶ Play**, **♥** (save) and **Page**.
  - **Next and previous:** the mouse wheel, the ↑ or ↓ arrow keys, or the arrow buttons. A position counter shows where you are, for example "3 / 60".
  - Games slide up and fade when you move on.
  - **✨ Tune** opens a drawer from the right with the For You settings: genres, words, the slider, likes and the hide switches.
- **Saved:** the games you ♥, kept on your PC (name, picture, creator and place), shown as tiles. Click ♥ again to remove one.
- **Finder:** a large search bar, category chips and filters, with results as tiles. Each tile has a picture, name and stats, a Play button that appears on hover, and ♥.
