# Sakura Discover Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A standalone Sakura-styled Windows app with a customizable For You feed and a Finder for Roblox games, using Roblox's public listings and no login.

**Architecture:** Pure logic (model, parsing, filtering and ranking, play history) lives in `Core*.cs` files that the test runner compiles without UI. Network access goes through one `RobloxClient` that takes an injectable `Func<string, string>` fetcher, so tests use saved replies. The WPF shell, theme and pages follow Sakura Launcher's patterns. The theme is copied from the launcher and adapted.

**Tech Stack:** C# 5, .NET Framework 4.8, WPF and `System.Web.Extensions` (JSON), compiled by `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. No packages.

**Spec:** `sakura-discover/docs/2026-11-28-sakura-discover-design.md`

All paths below are relative to `sakura-discover/`.

## Global Constraints

- Windows only. C# 5 language level (no `?.`, no string interpolation, no expression-bodied members), .NET Framework 4.8 and WPF.
- No login. Never read or send Roblox cookies.
- Data folder: `%LOCALAPPDATA%\SakuraDiscover`, with settings in `settings.json` there.
- Play link: `roblox://experiences/start?placeId=<rootPlaceId>`. Game page: `https://www.roblox.com/games/<rootPlaceId>`.
- Endpoints, all public:
  - `https://apis.roblox.com/explore-api/v1/get-sorts?sessionId=<guid>[&sortsPageToken=<t>]`
  - `https://apis.roblox.com/search-api/omni-search?searchQuery=<q>&sessionId=<guid>&pageType=all`
  - `https://games.roblox.com/v1/games?universeIds=<ids,max 50>`
  - `https://thumbnails.roblox.com/v1/games/icons?universeIds=<ids,max 50>&returnPolicy=PlaceHolder&size=256x256&format=Png&isCircular=false`
- Send the User-Agent `SakuraDiscover`, enable TLS 1.2, cache replies for 5 minutes, and use an 8-second timeout. Never loop requests: use at most 5 explore pages per load and 1 search page per query.
- Genre chips use Roblox's `genreL1` labels exactly: Simulation, Survival, Roleplay & Avatar Sim, Action, Shooter, Strategy, RPG, Sports & Racing, Party & Casual, Obby & Platformer, Adventure, Entertainment, Puzzle, Shopping, Education, Social.
- "Nearly empty" means `playerCount < 10`.
- Player buckets: Any; Empty-ish `< 50`; Small `50–999`; Busy `1000–49999`; Huge `>= 50000`.
- Minimum likes options: Any, 60, 70, 80, 90 (percent).
- Sponsored games (`isSponsored == true`) never appear in For You.

## Review Focus

1. **A game with no votes** (0 up, 0 down) must show "No ratings", rank as 0% likes, and pass the "Any" likes filter only. The test goes in Task 3.
2. **Roblox unreachable or a changed reply shape**: parsing returns an empty list instead of crashing, and the page shows "Couldn't reach Roblox. Try again in a moment." Tests go in Tasks 2 and 5.
3. **Blocked word casing and partial words**: "Brainrot" blocks "BRAINROT Tycoon" and "Steal a Brainrot" (case-insensitive substring). The test goes in Task 3.
4. **Nothing left after filtering** (every genre off and strict likes): the feed shows "No games match your choices. Try loosening a filter." without throwing, and Surprise me returns null. The test goes in Task 3.
5. **The same game in several categories**: it appears once, deduplicated by `UniverseId`. The test goes in Task 2.

---

## File Structure

| File | Responsibility |
|---|---|
| `build.ps1`, `test.ps1` | Build the exe; build and run tests (same pattern as the launcher) |
| `src/CoreModel.cs` | `Game`, `Settings` (load/save), `PlayerBucket`, `SortMode` |
| `src/CoreRoblox.cs` | Parse Roblox replies, plus `RobloxClient` (fetching, caching, batching) |
| `src/CoreRanking.cs` | Filtering, blocking, For You scoring, Surprise pick |
| `src/CoreHistory.cs` | Place IDs you've played, read from Roblox logs |
| `src/Theme.cs` | Copied from the launcher's `src/Theme.cs` (colors, styles, Motion, Art); keep the namespace `SakuraDiscover` |
| `src/App.cs` | Entry point, window shell, sidebar, installer, `--sandbox`/`--render` modes |
| `src/Cards.cs` | Game card control and async icon loading |
| `src/Pages.cs` | For You, Finder, Blocked and Settings pages |
| `tests/Tests.cs` | Test runner (same `Run`/`Check` style as the launcher) |
| `tests/samples/*.json` | Saved, trimmed real Roblox replies |

---

### Task 1: Project, model and settings

**Files:**
- Create: `build.ps1`, `test.ps1`, `src/CoreModel.cs`, `tests/Tests.cs`

**Interfaces:**
- Produces:
  - `class Game { long UniverseId; long RootPlaceId; string Name; string Creator; string Genre; long Players; long UpVotes; long DownVotes; bool Sponsored; string IconUrl; double LikeRatio /* get: up/(up+down), 0 if none */; bool HasRatings /* get */ }`
  - `enum PlayerBucket { Any, EmptyIsh, Small, Busy, Huge }`
  - `enum SortMode { Roblox, MostPlayers, BestRated, FewestPlayers }`
  - `class Settings` with properties: `List<string> LikedGenres`, `List<string> LikedWords`, `double Gems /* 0 popular … 1 hidden gems, default 0.5 */`, `int MinLikes /* default 70 */`, `bool HideEmpty /* default true */`, `bool HidePlayed /* default false */`, `List<long> Blocked`, `List<long> Dismissed`, `List<string> BlockedWords`, `string Theme /* default "SakuraPink" */`, `bool Petals /* default true */`, `static Settings Load(string file)`, `void Save(string file)`.
  - `static class AppPaths { static string DataDir; static string SettingsFile; }`
- `test.ps1` compiles `tests/Tests.cs` with every `src/Core*.cs` file, referencing `PresentationCore`, `WindowsBase`, `System.Xaml` and `System.Web.Extensions`. `build.ps1` compiles everything in `src/` as a winexe with the icon two-pass, like the launcher.

- [ ] **Step 1: Write failing tests** `settings defaults` and `settings round trip`:
  ```csharp
  var s = new Settings();
  Check(s.Gems == 0.5 && s.MinLikes == 70 && s.HideEmpty && !s.HidePlayed && s.Theme == "SakuraPink" && s.Petals && s.LikedGenres.Count == 0, "defaults");
  // round trip: set LikedGenres {"Survival"}, LikedWords {"horror"}, Blocked {42}, BlockedWords {"brainrot"}, Gems 0.8, save, load; all equal.
  // corrupt file "{{{" loads defaults; missing file loads defaults.
  ```
  Also `like ratio`: `new Game{UpVotes=90, DownVotes=10}.LikeRatio == 0.9`, `new Game().LikeRatio == 0 && !new Game().HasRatings`.
- [ ] **Step 2: Run `.\test.ps1`.** Expect a compile failure because `Settings` isn't defined.
- [ ] **Step 3: Implement `src/CoreModel.cs`.** `Settings` uses `JavaScriptSerializer` and writes atomically (temp file plus replace, like the launcher's `SafeFile`). Null lists after load become empty lists.
- [ ] **Step 4: Run `.\test.ps1`.** Expect `ALL PASSED`.
- [ ] **Step 5: Commit** with `git init` (first task) and the message "Sakura Discover: project, model, settings".

### Task 2: Parsing Roblox replies

**Files:**
- Create: `src/CoreRoblox.cs` (parsing part), `tests/samples/sorts.json`, `tests/samples/search.json`, `tests/samples/games.json`, `tests/samples/icons.json`

**Interfaces:**
- Consumes: `Game`.
- Produces:
  - `class Category { string Id; string Name; List<Game> Games; }`
  - `static class RobloxParse`:
    - `List<Category> Sorts(string json, out string nextToken)`: only `contentType == "Games"` sorts. Each game maps `universeId, rootPlaceId, name, playerCount, totalUpVotes, totalDownVotes, isSponsored, genreL1`.
    - `List<Game> Search(string json)`: games from `searchResults[].contents[]` where `contentGroupType == "Game"`. It also maps `creatorName`.
    - `void ApplyDetails(string json, IDictionary<long, Game> byUniverse)`: sets `Creator` from `data[].creator.name` and fills `Genre` if empty from `data[].genre_l1` when present.
    - `void ApplyIcons(string json, IDictionary<long, Game> byUniverse)`: sets `IconUrl` from `data[].imageUrl` by `targetId`.
    - `List<Game> Unique(IEnumerable<Game> games)`: keeps the first game per `UniverseId`, in order.

- [ ] **Step 1: Save the samples.** Fetch each endpoint once with PowerShell and trim them:
  - `sorts.json`: the first page, cut to 2 game sorts with 3 games each plus the `filters_v5` entry, with the real `nextSortsPageToken` kept. One game should appear in both sorts.
  - `search.json`: the "horror" search, trimmed to 3 games.
  - `games.json` and `icons.json`: for those universe IDs.
  - Add one invented search game with `totalUpVotes: 0, totalDownVotes: 0` for Review Focus 1.
- [ ] **Step 2: Write failing tests:**
  - `sorts parse`: 2 categories with 3 games each, the first game's fields equal to the sample's values, `nextToken` non-empty, and `Unique` over all games returning 5.
  - `search parse`: 4 games, `Creator` set from `creatorName`.
  - `details and icons apply`: `Creator` and `IconUrl` filled for each sample universe.
  - `bad replies`: `Sorts("nonsense", out t)` and `Search("{}")` return empty lists, and `t == null`.
- [ ] **Step 3: Run `.\test.ps1`.** Expect it to fail.
- [ ] **Step 4: Implement `RobloxParse`.** Use `JavaScriptSerializer` into `Dictionary<string, object>`, treat arrays as `IList`, read numbers with `Convert.ToInt64`, and catch every exception into an empty result.
- [ ] **Step 5: Run `.\test.ps1`.** Expect it to pass.
- [ ] **Step 6: Commit** with the message "Parse Roblox listings".

### Task 3: Filtering, blocking, For You ranking and Surprise

**Files:**
- Create: `src/CoreRanking.cs`

**Interfaces:**
- Consumes: `Game`, `Settings`, `PlayerBucket`, `SortMode`.
- Produces:
  - `static class Rank`:
    - `bool InBucket(long players, PlayerBucket b)`, using the bucket bounds in Global Constraints.
    - `bool IsBlocked(Game g, Settings s)`: true if the UniverseId is in `Blocked`, or if the name contains any `BlockedWords` entry (case-insensitive).
    - `List<Game> Finder(IEnumerable<Game> games, Settings s, PlayerBucket bucket, int minLikes, SortMode sort)`: removes blocked games, applies the bucket and `LikeRatio*100 >= minLikes` (with `minLikes == 0` meaning Any, which also keeps unrated games), then sorts. `Roblox` keeps the input order. Ties are broken by input order.
    - `double Score(Game g, Settings s)`:
      ```
      like = g.LikeRatio
      pop  = clamp(log10(g.Players + 1) / 6, 0, 1)
      fit  = (1 - s.Gems) * pop + s.Gems * (1 - pop)
      return 0.55 * like + 0.45 * fit
      ```
    - `List<Game> ForYou(IEnumerable<Game> pool, Settings s, ISet<long> playedPlaces, int refresh)`: removes blocked, dismissed and sponsored games. It applies `HideEmpty` (players >= 10) and `MinLikes`. It applies `HidePlayed`, which drops a game when `RootPlaceId` is in `playedPlaces`. It applies the genre rule: if `LikedGenres` is non-empty, keep a game when its `Genre` is liked or its name contains a `LikedWords` entry (case-insensitive). Games from keyword searches are passed in with the `Genre` "Search", and they are kept when the setting has words. It then orders by `Score + jitter`, where `jitter = (hash(UniverseId, refresh) % 1000) / 1000.0 * 0.06` is deterministic per refresh. Finally it removes duplicates.
    - `Game Surprise(IList<Game> candidates, Random random)` returns null when the list is empty.

- [ ] **Step 1: Write failing tests, with exact values:**
  - `buckets`: `InBucket(49, EmptyIsh)`, `!InBucket(50, EmptyIsh)`, `InBucket(50, Small)`, `InBucket(999, Small)`, `InBucket(1000, Busy)`, `InBucket(49999, Busy)` and `InBucket(50000, Huge)` are all true or false as written.
  - `blocked words`: with `BlockedWords {"Brainrot"}`, the games "BRAINROT Tycoon" and "Steal a Brainrot" are blocked, and "Brain Rotation" isn't (Review Focus 3).
  - `finder filters and sorts`: four games A(players 5, 90/10), B(2000, 70/30), C(60000, 95/5), D(300, 0/0). With Any and 0 likes: MostPlayers gives C,B,D,A; FewestPlayers gives A,D,B,C; BestRated gives C,A,B,D. With `minLikes = 80` the result is C,A, and D is excluded (Review Focus 1). Busy gives only B.
  - `score`: for `Players = 999999, LikeRatio 1`, `Gems 0` gives `≈ 1.0` (±0.001) and `Gems 1` gives `0.55` (±0.001).
  - `for you rules`: genres {Survival}, words {"horror"}. Survival game: kept. Action game named "Horror Hotel": kept. Action game without the word: dropped. Sponsored Survival game: dropped. Survival game with 5 players and `HideEmpty`: dropped. Survival game whose RootPlaceId is played and `HidePlayed`: dropped. Dismissed game: dropped.
  - `for you empty`: with every game filtered out, it returns an empty list and `Surprise(empty, new Random(1)) == null` (Review Focus 4).
  - `refresh changes order but not membership`: `ForYou(..., 1)` and `ForYou(..., 2)` hold the same set, and for a pool of 20 near-equal games the order differs.
- [ ] **Step 2: Run `.\test.ps1`.** Expect it to fail.
- [ ] **Step 3: Implement `Rank`.**
- [ ] **Step 4: Run `.\test.ps1`.** Expect it to pass.
- [ ] **Step 5: Commit** with the message "Filtering, blocking and For You ranking".

### Task 4: Played history from Roblox logs

**Files:**
- Create: `src/CoreHistory.cs`

**Interfaces:**
- Produces: `static class History { static HashSet<long> PlayedPlaces(string logsFolder); static string DefaultLogsFolder; }`. It reads every `*_Player_*.log` (not `CrashHandler`) with `FileShare.ReadWrite`, matches `! Joining game '<guid>' place (\d+)` and returns the place IDs. A missing folder returns an empty set. An unreadable file is skipped.

- [ ] **Step 1: Write the failing test** `played history`. Use a temp folder with 2 player logs (one with joins to places 111 and 222, one with 222 again), a CrashHandler log with place 999, and a junk file. The result must be {111, 222}. A missing folder gives an empty set.
- [ ] **Step 2: Run `.\test.ps1`.** Expect it to fail.
- [ ] **Step 3: Implement it.**
- [ ] **Step 4: Run `.\test.ps1`.** Expect it to pass.
- [ ] **Step 5: Commit** with the message "Read played games from Roblox logs".

### Task 5: RobloxClient (fetching, caching, batching)

**Files:**
- Modify: `src/CoreRoblox.cs` (add the client)

**Interfaces:**
- Consumes: `RobloxParse`, `Game`, `Category`.
- Produces: `class RobloxClient`:
  - `RobloxClient(Func<string, string> fetch, Func<DateTime> now)`
  - `static RobloxClient Web()`: a real `WebClient` fetcher with UTF-8, TLS 1.2, the `SakuraDiscover` User-Agent and an 8 s timeout.
  - `List<Category> Categories()`: up to 5 explore pages, cached.
  - `List<Game> Search(string query)`: 1 page, cached per query, with the query URL-encoded.
  - `void FillDetails(IList<Game> games)`: creator and icon, in batches of at most 50 IDs, skipping games already filled.
  - `string LastError`: null after success, otherwise "Couldn't reach Roblox. Try again in a moment."
  - The cache key is the URL with `sessionId` removed. The TTL is 5 minutes. A failed fetch is not cached.

- [ ] **Step 1: Write failing tests**, using a fake fetcher that counts calls and serves the saved samples:
  - `client caches`: two `Categories()` calls within 5 minutes make one call per page. After the fake clock moves 6 minutes forward, it fetches again.
  - `client batches`: `FillDetails` on 120 games makes 3 games calls and 3 icons calls, and every URL holds 50 IDs or fewer.
  - `client survives failure`: when the fetcher throws `System.Net.WebException`, `Categories()` returns empty and `LastError` holds the message above (Review Focus 2). The next successful call clears `LastError`.
  - `client pages stop`: when every reply has a next token, it fetches 5 explore pages at most.
- [ ] **Step 2: Run `.\test.ps1`.** Expect it to fail.
- [ ] **Step 3: Implement `RobloxClient`.**
- [ ] **Step 4: Run `.\test.ps1`.** Expect it to pass.
- [ ] **Step 5: Live check:** a PowerShell script loads `build\SakuraDiscover.exe`, calls `RobloxClient.Web().Categories()`, and prints the category count (expected about 26 or more) and the first game with its creator and icon after `FillDetails`.
- [ ] **Step 6: Commit** with the message "Roblox client with caching and batching".

### Task 6: Window shell and theme

**Files:**
- Create: `src/Theme.cs` (copied from the launcher and renamed into the namespace), `src/App.cs`

**Interfaces:**
- Consumes: `Settings`, `AppPaths`, `Theme`, `Motion`, `Art`.
- Produces: `partial class MainWindow : Window` with:
  - `void ShowPage(string name)` for `"For You" | "Finder" | "Blocked" | "Settings"`;
  - `void Say(string message)`;
  - `bool Try(Action change)` (save on success, show the error on failure);
  - `RobloxClient Client`;
  - `HashSet<long> Played`.
- Command line: `--sandbox <dir>` uses `<dir>\data` for settings and a fake client fed from `tests/samples` (copied next to the exe). `--render <dir>` saves a PNG of every page.
- The shell has the launcher's layout: blossom logo with the title "Sakura\nDiscover", falling petals, the sidebar with 4 items (icons: For You = blossom, Finder = ``, Blocked = ``, Settings = ``), a content panel, and window buttons. Appearance follows `Settings.Theme` and `Settings.Petals`.

- [ ] **Step 1: Build** with `.\build.ps1`. Expect "Built …SakuraDiscover.exe".
- [ ] **Step 2: Render** with `build\SakuraDiscover.exe --sandbox <scratch> --render <scratch>\shots` and expect exit code 0 and 4 PNGs. Look at `ForYou-SakuraPink.png`: it should show the logo, petals, the sidebar with "For You" selected and an empty panel.
- [ ] **Step 3: Commit** with the message "Window shell and Sakura theme".

### Task 7: Game cards

**Files:**
- Create: `src/Cards.cs`

**Interfaces:**
- Consumes: `Game`, `MainWindow.Try`, `Settings`.
- Produces: `FrameworkElement GameCard(Game g, Action onChanged)` (a `MainWindow` method) and `void LoadIcon(Image target, string url)`.
  - The card is 196 px wide, with the icon at 172×172 and rounded corners.
  - It shows the name (2 lines at most, with ellipsis), then the creator (muted, or nothing when unknown), then "`<players>` playing", formatted as 1.2k or 3.4M, then "`<like>%` 👍", or "No ratings" when `!HasRatings`.
  - **Play** opens the play link with `Process.Start`. **Game page** opens the page link.
  - A "⋯" menu holds **Not interested** (adds to `Dismissed`, then `onChanged`) and **Block** (adds to `Blocked`, then `onChanged`).
  - Icons download on a background thread into a memory cache keyed by URL, then are set on the UI thread. A failed download leaves the blossom placeholder.
  - Cards fade in with `Motion.Reveal` and get a hover lift via a scale animation.
- Number formatting: `string Fmt.Players(long n)`, a public static in `src/CoreModel.cs` so it's testable.

- [ ] **Step 1: Write the failing test** `player formatting`: 999 gives "999", 1000 gives "1k", 1234 gives "1.2k", 56789 gives "56.8k", 1200000 gives "1.2M".
- [ ] **Step 2: Run `.\test.ps1`.** Expect it to fail.
- [ ] **Step 3: Implement `Fmt.Players`, `GameCard` and `LoadIcon`.**
- [ ] **Step 4: Run the tests, then build and render.** Cards show in the sandbox pages once Tasks 8 and 9 place them. For now, confirm the build succeeds.
- [ ] **Step 5: Commit** with the message "Game cards".

### Task 8: For You page

**Files:**
- Modify: `src/Pages.cs` (create the For You part)

**Interfaces:**
- Consumes: `RobloxClient.Categories`, `RobloxClient.Search`, `RobloxClient.FillDetails`, `Rank.ForYou`, `History.PlayedPlaces`, `GameCard`.
- Produces: `UIElement ForYouPage()`.
  - **Top bar:**
    - a **Customize** toggle that expands a card with genre chips (toggle buttons using the Choice style), a words box with Add plus removable word pills, the **Popular ↔ Hidden gems** slider (0 to 1, saved when released), a minimum likes combo (Any, 60, 70, 80, 90), and the switches **Hide nearly-empty games** and **Hide games I've already played**;
    - **Refresh**, which increments the refresh counter.
  - **Loading:** a background thread builds the pool from every category game plus `Search(word)` for each liked word, with search games' `Genre` set to "Search". Shown games get `FillDetails` for the first 40. While loading, show "Finding games for you…". On error, show `LastError`. With nothing left, show "No games match your choices. Try loosening a filter."
  - **The grid:** a `WrapPanel` of cards inside a ScrollViewer, at most 60 cards with **Show more** for the next 60. Any customize change re-ranks in place without fetching again, and dismissing or blocking removes that card with a fade.

- [ ] **Step 1: Build and render in sandbox.** Check `ForYou-SakuraPink.png`: it should show the Customize bar and the sample games as cards.
- [ ] **Step 2: UI check** with a UI Automation script in sandbox:
  - toggle the "Survival" chip, then check that `settings.json` `LikedGenres` contains "Survival";
  - press **Not interested** on the first card, then check that `Dismissed` gained its ID and that the card count dropped by 1.
- [ ] **Step 3: Commit** with the message "For You page".

### Task 9: Finder page

**Files:**
- Modify: `src/Pages.cs` (the Finder part)

**Interfaces:**
- Consumes: `RobloxClient`, `Rank.Finder`, `Rank.Surprise`, `GameCard`.
- Produces: `UIElement FinderPage()`.
  - **Search box:** Enter searches. An empty search shows the selected category.
  - **Category pills:** one per `Category.Name`, scrolling horizontally, with the first selected.
  - **Filters:** a Players combo (Any, Empty-ish (under 50), Small (50–1k), Busy (1k–50k), Huge (50k+)), a Min likes combo (Any, 60%, 70%, 80%, 90%), and a Sort combo (Roblox order, Most players, Best rated, Fewest players).
  - **Surprise me:** opens an overlay card showing one random match large, with Play, Game page, Another and Close. When nothing matches, it says "Nothing matches these filters."
  - Results use the same grid and the same messages as For You.

- [ ] **Step 1: Build and render in sandbox.** Check `Finder-SakuraPink.png`: it should show the search box, pills, three filters and cards.
- [ ] **Step 2: UI check** in sandbox: type "horror" and press Enter, then check that the card count equals the sample search count minus any blocked games. Choose Sort = Fewest players, then check that the first card's players are the smallest. Press Surprise me, then check that the overlay shows a Play button.
- [ ] **Step 3: Commit** with the message "Finder page".

### Task 10: Blocked and Settings pages, installer, README

**Files:**
- Modify: `src/Pages.cs`, `src/App.cs`
- Create: `README.md`, `.gitignore` (`build/`)

**Interfaces:**
- Produces:
  - `BlockedPage()`: the blocked games list (name, if known, plus Unblock) and blocked words (add or remove).
  - `SettingsPage()`:
    - theme choice (Dark, Light, Sakura Pink) and the petals switch;
    - **Add to Start menu and desktop**, which copies the exe to `%LOCALAPPDATA%\SakuraDiscover\SakuraDiscover.exe` and creates the shortcuts "Sakura Discover.lnk" with `IconLocation = <exe>,0` and the old file deleted first, like the launcher's `Shortcuts.Create`;
    - **Clear dismissed games**.
  - `--install` command line: installs without showing the window.

- [ ] **Step 1: Write the failing test** `shortcut names the icon`: the same assertions as the launcher's `ShortcutIcon` test, against `Shortcuts.Create` copied into `src/CoreModel.cs`.
- [ ] **Step 2: Run `.\test.ps1`, implement until it passes, then run the full suite.** Expect `ALL PASSED`.
- [ ] **Step 3: Build, render all 4 pages, look at each PNG,** and run the UI checks from Tasks 8 and 9 again.
- [ ] **Step 4: Write `README.md`.** Cover the features from the spec, the download link to the latest release, the unsigned-app note, building from source, and the line "Sakura Discover is an independent project. It isn't affiliated with Roblox Corporation."
- [ ] **Step 5: Commit** with the message "Blocked and Settings pages, installer, README".
- [ ] **Step 6: Ask the user before creating the GitHub repo `sakura-discover` and the v1.0.0 release.** Pushing needs their go-ahead.
