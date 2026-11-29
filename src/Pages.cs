// The pages: the swipe For You feed, Finder, Saved, Blocked and Settings. Network work runs off the UI thread.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SakuraDiscover
{
    partial class MainWindow
    {
        const string Loading = "Finding games for you...";
        const string NothingMatches = "No games match your choices. Try loosening a filter.";
        const int PageSize = 60;

        static readonly string[] Genres =
        {
            "Simulation", "Survival", "Roleplay & Avatar Sim", "Action", "Shooter", "Strategy", "RPG", "Sports & Racing",
            "Party & Casual", "Obby & Platformer", "Adventure", "Entertainment", "Puzzle", "Shopping", "Education", "Social"
        };
        static readonly int[] LikeOptions = { 0, 60, 70, 80, 90 };

        // Every game seen so far, so the Blocked page can show names.
        readonly Dictionary<long, Game> known = new Dictionary<long, Game>();

        void Remember(IEnumerable<Game> games)
        {
            foreach (var g in games) if (!known.ContainsKey(g.UniverseId)) known[g.UniverseId] = g;
        }

        // Runs slow work on a background thread, then the result on the UI thread.
        void RunInBackground<T>(Func<T> work, Action<T> done)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                T result;
                try { result = work(); }
                catch (Exception) { result = default(T); }
                Dispatcher.BeginInvoke(new Action(() => done(result)));
            });
        }

        // ---------- small building blocks ----------

        static TextBlock Text(string text, double size, bool muted)
        {
            var block = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
            if (muted) block.SetResourceReference(TextBlock.ForegroundProperty, "MutedFg");
            return block;
        }

        // A page heading: a big title with a gradient underline and a one-line hint.
        static UIElement Header(string title, string hint)
        {
            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            stack.Children.Add(new TextBlock { Text = title, FontSize = 30, FontWeight = FontWeights.Bold });
            var line = new Border { Width = 46, Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 6) };
            line.SetResourceReference(Border.BackgroundProperty, "AccentGrad");
            stack.Children.Add(line);
            if (hint != null) stack.Children.Add(Text(hint, 13, true));
            return stack;
        }

        static Border Card(string title, params UIElement[] children)
        {
            var stack = new StackPanel();
            if (title != null)
            {
                var heading = Text(title, 15, false);
                heading.FontWeight = FontWeights.SemiBold;
                heading.Margin = new Thickness(0, 0, 0, 8);
                stack.Children.Add(heading);
            }
            foreach (var child in children) stack.Children.Add(child);
            var card = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 12), Child = stack };
            card.SetResourceReference(Border.BackgroundProperty, "PanelBg");
            return card;
        }

        static Button Action(string label, Action run)
        {
            var button = new Button { Content = label, Margin = new Thickness(0, 6, 8, 0), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 7, 14, 7) };
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            if (run != null) button.Click += (s, e) => run();
            return button;
        }

        static StackPanel Row(params UIElement[] children)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var child in children) row.Children.Add(child);
            return row;
        }

        CheckBox Switch(string label, bool value, Action<bool> changed)
        {
            var box = new CheckBox { Content = label, IsChecked = value };
            box.SetResourceReference(StyleProperty, "Switch");
            System.Windows.Automation.AutomationProperties.SetName(box, label);
            box.Checked += (s, e) => changed(true);
            box.Unchecked += (s, e) => changed(false);
            return box;
        }

        static Style chipStyle;

        // A pill that can be switched on and off (genres). Reacts to clicks, the keyboard and accessibility tools alike.
        ToggleButton Chip(string label, bool on, Action<bool> changed)
        {
            if (chipStyle == null)
                chipStyle = (Style)XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ToggleButton'>
  <Setter Property='Foreground' Value='{DynamicResource TextFg}'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Margin' Value='0,0,6,6'/>
  <Setter Property='Template'><Setter.Value>
    <ControlTemplate TargetType='ToggleButton'>
      <Grid>
        <Border x:Name='box' CornerRadius='15' BorderThickness='1.5' BorderBrush='{DynamicResource Line}' Background='{DynamicResource HoverBg}'/>
        <Border x:Name='on' CornerRadius='15' Background='{DynamicResource AccentGrad}' Visibility='Hidden'/>
        <ContentPresenter Margin='13,5'/>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
        <Trigger Property='IsChecked' Value='True'>
          <Setter TargetName='on' Property='Visibility' Value='Visible'/>
          <Setter Property='Foreground' Value='White'/>
        </Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate>
  </Setter.Value></Setter>
</Style>");
            var chip = new ToggleButton { Content = label, IsChecked = on, Style = chipStyle };
            System.Windows.Automation.AutomationProperties.SetName(chip, label);
            chip.Checked += (s, e) => changed(true);
            chip.Unchecked += (s, e) => changed(false);
            return chip;
        }

        // A removable word pill ("horror  ✕").
        UIElement WordPill(string word, Action remove)
        {
            var x = new Button { Content = "✕", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(6, 0, 0, 0), FontSize = 10, ToolTip = "Remove " + word };
            System.Windows.Automation.AutomationProperties.SetName(x, "Remove " + word);
            x.Click += (s, e) => remove();
            var pill = new Border { CornerRadius = new CornerRadius(15), Padding = new Thickness(13, 3, 4, 3), Margin = new Thickness(0, 0, 6, 6), Child = Row(new TextBlock { Text = word, VerticalAlignment = VerticalAlignment.Center }, x) };
            pill.SetResourceReference(Border.BackgroundProperty, "HoverBg");
            return pill;
        }

        ComboBox Combo(string name, IEnumerable<string> items, int selected, Action<int> changed)
        {
            var combo = new ComboBox { Width = 170, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            foreach (var item in items) combo.Items.Add(item);
            combo.SelectedIndex = Math.Max(0, selected);
            System.Windows.Automation.AutomationProperties.SetName(combo, name);
            combo.SelectionChanged += (s, e) => changed(combo.SelectedIndex);
            return combo;
        }

        static UIElement Labeled(string label, UIElement control)
        {
            var text = Text(label, 12, true);
            text.Margin = new Thickness(2, 0, 0, 4);
            var stack = new StackPanel();
            stack.Children.Add(text);
            stack.Children.Add(control);
            return stack;
        }

        void ShowMessage(Panel host, string message)
        {
            if (host == null) return;
            host.Children.Clear();
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 40, 0, 0) };
            var logo = Art.Logo(64);
            logo.Opacity = 0.7;
            stack.Children.Add(logo);
            var text = Text(message, 15, true);
            text.TextAlignment = TextAlignment.Center;
            text.MaxWidth = 420;
            text.Margin = new Thickness(0, 12, 0, 0);
            stack.Children.Add(text);
            host.Children.Add(stack);
            Motion.Reveal(stack, 8, 260, 0);
        }

        // Fills a host with tiles (or a message), with "Show more" when the list is long.
        void ShowGames(Panel host, List<Game> games, int shown, string emptyMessage, Action showMore, Action changed)
        {
            host.Children.Clear();
            if (games.Count == 0) { ShowMessage(host, emptyMessage); return; }
            var wrap = new WrapPanel();
            int i = 0;
            foreach (var g in games.Take(shown))
            {
                var card = GameCard(g, changed);
                if (revealingGrid) Motion.Reveal(card, 12, 300, Math.Min(i++, 12) * 30);
                wrap.Children.Add(card);
            }
            var stack = new StackPanel();
            stack.Children.Add(wrap);
            if (games.Count > shown)
            {
                var more = Action("Show more (" + (games.Count - shown) + " left)", showMore);
                more.HorizontalAlignment = HorizontalAlignment.Center;
                stack.Children.Add(more);
            }
            host.Children.Add(stack);
        }

        bool revealingGrid = true;

        // Adds creators and pictures to the games on screen, then redraws once without animation.
        void FillShown(List<Game> shown, Action redraw)
        {
            var missing = shown.Where(g => g.Creator == null || g.IconUrl == null).ToList();
            if (missing.Count == 0) return;
            RunInBackground(() => Client.FillDetails(missing), asked =>
            {
                if (asked == 0) return;   // nothing new to show
                revealingGrid = false;
                redraw();
                revealingGrid = true;
            });
        }

        // ---------- For You: the swipe feed ----------

        List<Game> forYouPool;
        string forYouPoolWords;
        bool forYouLoading;
        int refresh = 1;
        SwipeQueue queue;
        Grid stage, drawerLayer;
        TextBlock position;
        Button upButton, downButton;
        DateTime lastWheel = DateTime.MinValue;
        DispatcherTimer rerank;

        string WordsKey() { return string.Join("|", Settings.LikedWords.Select(w => w.ToLowerInvariant()).OrderBy(w => w)); }

        Button RoundButton(string glyph, string name, double size, Action run)
        {
            var b = new Button { Content = glyph, Width = size, Height = size, FontSize = size * 0.38, ToolTip = name };
            b.SetResourceReference(StyleProperty, "Round");
            b.SetResourceReference(Control.BackgroundProperty, "PanelBg");
            System.Windows.Automation.AutomationProperties.SetName(b, name);
            b.Click += (s, e) => run();
            return b;
        }

        UIElement ForYouPage()
        {
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition());
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

            stage = new Grid { ClipToBounds = false };
            root.Children.Add(stage);

            // Up and down on the right, with where you are in the feed.
            var side = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            upButton = RoundButton("↑", "Previous game", 50, SwipePrevious);
            downButton = RoundButton("↓", "Next game", 50, SwipeNext);
            position = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 12), FontSize = 13, FontWeight = FontWeights.SemiBold };
            var hint = Text("scroll\nor ↑ ↓", 11, true);
            hint.TextAlignment = TextAlignment.Center;
            hint.Margin = new Thickness(0, 14, 0, 0);
            side.Children.Add(upButton); side.Children.Add(position); side.Children.Add(downButton); side.Children.Add(hint);
            Grid.SetColumn(side, 1);
            root.Children.Add(side);

            // Tune and Refresh float in the top corner.
            var tools = Row(Action("✨ Tune", OpenTune), Action("↻ Refresh", () => { refresh++; forYouPool = null; queue = null; LoadForYou(); }));
            tools.HorizontalAlignment = HorizontalAlignment.Right;
            tools.VerticalAlignment = VerticalAlignment.Top;
            tools.Margin = new Thickness(0, -8, 0, 0);
            Grid.SetColumnSpan(tools, 2);
            root.Children.Add(tools);

            drawerLayer = new Grid();
            Grid.SetColumnSpan(drawerLayer, 2);
            root.Children.Add(drawerLayer);

            root.PreviewMouseWheel += (s, e) =>
            {
                if (drawerLayer.Children.Count > 0) return;
                e.Handled = true;
                if (DateTime.UtcNow - lastWheel < TimeSpan.FromMilliseconds(380)) return;   // one game per flick
                lastWheel = DateTime.UtcNow;
                if (e.Delta < 0) SwipeNext(); else SwipePrevious();
            };

            if (queue != null && forYouPool != null && forYouPoolWords == WordsKey()) ShowCurrent(0);
            else LoadForYou();
            return root;
        }

        void LoadForYou()
        {
            if (forYouPool != null && forYouPoolWords == WordsKey()) { DrawForYou(); return; }
            if (forYouLoading) return;
            forYouLoading = true;
            ShowMessage(stage, Loading);
            UpdatePosition();
            var words = Settings.LikedWords.ToList();
            RunInBackground(() =>
            {
                var pool = Client.Categories().SelectMany(c => c.Games).ToList();
                foreach (var word in words)
                    foreach (var g in Client.Search(word)) { if (g.Genre == null) g.Genre = "Search"; pool.Add(g); }
                return pool;
            }, pool =>
            {
                forYouLoading = false;
                forYouPool = pool ?? new List<Game>();
                forYouPoolWords = WordsKey();
                Remember(forYouPool);
                DrawForYou();
            });
        }

        // Re-ranks the feed and keeps the game on screen when it still fits.
        void DrawForYou()
        {
            if (stage == null || forYouPool == null) return;
            if (forYouPool.Count == 0) { ShowMessage(stage, Client.LastError ?? NothingMatches); queue = null; UpdatePosition(); SetBackdrop(null); return; }
            var feed = Rank.ForYou(forYouPool, Settings, Played, refresh);
            if (queue == null) queue = new SwipeQueue(feed);
            else queue.Replace(feed);
            ShowCurrent(0);
        }

        void UpdatePosition()
        {
            if (position == null) return;
            position.Text = queue == null ? "" : queue.Position;
            if (upButton != null) upButton.IsEnabled = queue != null && queue.Index > 0;
            if (downButton != null) downButton.IsEnabled = queue != null && queue.Index + 1 < queue.Count;
        }

        public void SwipeNext()
        {
            if (queue == null) return;
            if (queue.Next()) ShowCurrent(1);
            else Say("That's everything for now. Press Refresh for a new mix, or Tune to widen your feed.");
        }

        public void SwipePrevious()
        {
            if (queue != null && queue.Previous()) ShowCurrent(-1);
        }

        void Dismiss(Game g)
        {
            if (queue == null || !Try(() => { if (!Settings.Dismissed.Contains(g.UniverseId)) Settings.Dismissed.Add(g.UniverseId); })) return;
            queue.Remove(g.UniverseId);   // that exact game, even if the cards are mid-swap
            Say("Got it, less like that.");
            ShowCurrent(1);
        }

        // Swaps in the current game: the old card drifts away, the new one rises in, and the backdrop follows.
        void ShowCurrent(int direction)
        {
            if (stage == null) return;
            UpdatePosition();
            var g = queue == null ? null : queue.Current;
            if (g == null) { ShowMessage(stage, NothingMatches); SetBackdrop(null); return; }

            var old = stage.Children.OfType<FrameworkElement>().ToList();
            var card = BigCard(g, () => Dismiss(g));
            stage.Children.Add(card);
            if (direction == 0 || !Motion.Enabled)
            {
                foreach (var o in old) stage.Children.Remove(o);
                if (direction == 0 && old.Count == 0) Motion.Reveal(card, 20, 360, 0);
            }
            else
            {
                foreach (var o in old)
                {
                    var leaving = o;
                    var move = new TranslateTransform();
                    leaving.RenderTransform = move;
                    leaving.IsHitTestVisible = false;
                    var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220));
                    fade.Completed += (s, e) => stage.Children.Remove(leaving);
                    leaving.BeginAnimation(OpacityProperty, fade);
                    move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-90 * direction, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
                }
                Motion.Reveal(card, 110 * direction, 380, 60);
            }
            SetBackdrop(g.IconUrl);
            Prefetch();
        }

        // Fetches creators and pictures for the current game and the next few, then refreshes the card in place.
        void Prefetch()
        {
            if (queue == null || queue.Current == null) return;
            var current = queue.Current;
            var upcoming = new List<Game>();
            for (int i = 0; i < 6 && queue.Index + i < queue.Count; i++) upcoming.Add(queue.At(queue.Index + i));
            var missing = upcoming.Where(g => g != null && (g.Creator == null || g.IconUrl == null)).ToList();
            if (missing.Count == 0) return;
            RunInBackground(() => { Client.FillDetails(missing); return true; }, ok =>
            {
                if (queue != null && queue.Current == current && page == "For You")
                {
                    stage.Children.Clear();
                    stage.Children.Add(BigCard(current, () => Dismiss(current)));
                    SetBackdrop(current.IconUrl);
                }
            });
        }

        // The big card in the middle of For You.
        FrameworkElement BigCard(Game g, Action dismiss)
        {
            const double size = 380;
            var stack = new StackPanel();
            stack.Children.Add(Picture(g, size, 24));

            var name = new TextBlock { Text = Clean(g.Name), FontSize = 26, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 70, Margin = new Thickness(2, 14, 2, 0), MaxWidth = size };
            stack.Children.Add(name);
            if (g.Creator != null)
            {
                var by = Text("by " + g.Creator, 14, true);
                by.Margin = new Thickness(2, 2, 2, 0);
                stack.Children.Add(by);
            }

            var pills = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            pills.Children.Add(StatPill("● " + Fmt.Players(g.Players) + " playing"));
            pills.Children.Add(StatPill(LikesText(g)));
            if (g.Genre != null && g.Genre != "Search") pills.Children.Add(StatPill(g.Genre));
            stack.Children.Add(pills);

            var nope = RoundButton("✕", "Not for me", 56, dismiss);
            var play = new Button { Content = "▶  Play", Width = 180, Height = 54, Margin = new Thickness(14, 0, 14, 0) };
            play.SetResourceReference(StyleProperty, "Launch");
            System.Windows.Automation.AutomationProperties.SetName(play, "Play " + Clean(g.Name));
            play.Click += (s, e) => Play(g);
            var heart = Heart(g, 56, null);
            var buttons = Row(nope, play, heart);
            buttons.HorizontalAlignment = HorizontalAlignment.Center;
            buttons.Margin = new Thickness(0, 16, 0, 0);
            stack.Children.Add(buttons);

            var pageLink = new Button { Content = "Open game page ↗", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
            pageLink.Click += (s, e) => Open(PageLink(g));
            stack.Children.Add(pageLink);

            var card = new Border
            {
                Child = stack, Padding = new Thickness(24, 24, 24, 16), CornerRadius = new CornerRadius(32), BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Width = size + 50, ContextMenu = MoreMenu(g, DrawForYou)
            };
            card.SetResourceReference(Border.BackgroundProperty, "PanelBg");
            card.SetResourceReference(Border.BorderBrushProperty, "Line");
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 40, ShadowDepth = 8, Opacity = 0.35 };
            System.Windows.Automation.AutomationProperties.SetName(card, "Now showing " + Clean(g.Name));
            return card;
        }

        // ✨ Tune: a drawer from the right with everything that shapes the feed.
        void OpenTune()
        {
            if (drawerLayer == null || drawerLayer.Children.Count > 0) return;
            var shade = new Border { Background = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)), CornerRadius = new CornerRadius(16) };
            var panel = new Border { Width = 430, HorizontalAlignment = HorizontalAlignment.Right, CornerRadius = new CornerRadius(24), Padding = new Thickness(22, 18, 22, 18), BorderThickness = new Thickness(1) };
            panel.SetResourceReference(Border.BackgroundProperty, "CardBg");
            panel.SetResourceReference(Border.BorderBrushProperty, "Line");
            Action close = () =>
            {
                Settings.Save(settingsFile);
                var slide = new TranslateTransform();
                panel.RenderTransform = slide;
                var out1 = new DoubleAnimation(460, TimeSpan.FromMilliseconds(Motion.Enabled ? 240 : 0)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
                out1.Completed += (s, e) => drawerLayer.Children.Clear();
                slide.BeginAnimation(TranslateTransform.XProperty, out1);
                Fade(shade, 0);
            };
            shade.MouseLeftButtonDown += (s, e) => close();

            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var done = Action("Done", close);
            done.Margin = new Thickness(0);
            DockPanel.SetDock(done, Dock.Right);
            top.Children.Add(done);
            top.Children.Add(new TextBlock { Text = "✨ Tune your feed", FontSize = 20, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
            var body = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            body.Children.Add(top);
            body.Children.Add(new ScrollViewer { Content = TuneControls(), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            panel.Child = body;

            drawerLayer.Children.Add(shade);
            drawerLayer.Children.Add(panel);
            if (Motion.Enabled)
            {
                var slideIn = new TranslateTransform(460, 0);
                panel.RenderTransform = slideIn;
                slideIn.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(380)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 } });
                shade.Opacity = 0;
                Fade(shade, 1);
            }
        }

        UIElement TuneControls()
        {
            var genres = new WrapPanel();
            foreach (var genre in Genres)
            {
                var name = genre;
                genres.Children.Add(Chip(name, Settings.LikedGenres.Contains(name), on =>
                {
                    if (Try(() => { Settings.LikedGenres.Remove(name); if (on) Settings.LikedGenres.Add(name); })) RankSoon();
                }));
            }

            var words = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            Action drawWords = null;
            drawWords = () =>
            {
                words.Children.Clear();
                foreach (var w in Settings.LikedWords.ToList())
                {
                    var word = w;
                    words.Children.Add(WordPill(word, () => { if (Try(() => Settings.LikedWords.Remove(word))) { drawWords(); LoadForYou(); } }));
                }
            };
            drawWords();
            var wordBox = new TextBox { Width = 230, Margin = new Thickness(0, 6, 8, 0), ToolTip = "A word like horror, tycoon or anime" };
            System.Windows.Automation.AutomationProperties.SetName(wordBox, "Word I like");
            Action addWord = () =>
            {
                var word = wordBox.Text.Trim();
                if (word.Length == 0) return;
                if (!Settings.LikedWords.Any(w => string.Equals(w, word, StringComparison.OrdinalIgnoreCase)) && Try(() => Settings.LikedWords.Add(word)))
                {
                    wordBox.Text = "";
                    drawWords();
                    LoadForYou();
                }
            };
            wordBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) addWord(); };

            var slider = new Slider { Minimum = 0, Maximum = 1, Value = Settings.Gems, Width = 220, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, SmallChange = 0.1, LargeChange = 0.25 };
            System.Windows.Automation.AutomationProperties.SetName(slider, "Popular to hidden gems");
            slider.ValueChanged += (s, e) => { Settings.Gems = Math.Round(slider.Value, 2); RankSoon(); };

            var likes = Combo("Minimum likes", LikeOptions.Select(v => v == 0 ? "Any" : v + "%+"), Array.IndexOf(LikeOptions, Settings.MinLikes), i =>
            {
                if (Try(() => Settings.MinLikes = LikeOptions[i])) RankSoon();
            });

            var stack = new StackPanel();
            Action<string, string> section = (title, hint) =>
            {
                var heading = new TextBlock { Text = title, FontSize = 14.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 2) };
                stack.Children.Add(heading);
                if (hint != null) { var h = Text(hint, 12, true); h.Margin = new Thickness(0, 0, 0, 6); stack.Children.Add(h); }
            };
            section("Genres I like", "Pick none to see every genre.");
            stack.Children.Add(genres);
            section("Words I like", "Finds games by name, like horror or tycoon.");
            stack.Children.Add(Row(wordBox, Action("Add", addWord)));
            stack.Children.Add(words);
            section("Popular or hidden gems?", null);
            stack.Children.Add(Row(Text("Popular", 13, false), slider, Text("Gems", 13, false)));
            section("Minimum likes", null);
            stack.Children.Add(likes);
            section("Hide", null);
            stack.Children.Add(Switch("Nearly-empty games", Settings.HideEmpty, on => { if (Try(() => Settings.HideEmpty = on)) RankSoon(); }));
            stack.Children.Add(Switch("Games I've already played", Settings.HidePlayed, on => { if (Try(() => Settings.HidePlayed = on)) RankSoon(); }));
            return stack;
        }

        // Re-ranks shortly after the last change, so dragging the slider stays smooth.
        void RankSoon()
        {
            if (rerank == null)
            {
                rerank = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                rerank.Tick += (s, e) => { rerank.Stop(); Settings.Save(settingsFile); DrawForYou(); };
            }
            rerank.Stop();
            rerank.Start();
        }

        // ---------- Finder ----------

        List<Category> categories;
        bool categoriesLoading;
        string category;
        List<Game> searchResults;
        string searchQuery;
        PlayerBucket bucket = PlayerBucket.Any;
        int finderLikes;
        SortMode sort = SortMode.Roblox;
        int finderShown = PageSize;
        Grid finderHost, finderOverlay;
        WrapPanel pills;

        UIElement FinderPage()
        {
            var dock = new DockPanel();
            var header = Header("Finder", "Search every Roblox game, then filter it your way.");
            DockPanel.SetDock(header, Dock.Top);
            dock.Children.Add(header);

            var search = new TextBox { Width = 440, Height = 40, FontSize = 15, Text = searchQuery ?? "", VerticalContentAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(search, "Search games");
            Action runSearch = () => Search(search.Text);
            search.KeyDown += (s, e) => { if (e.Key == Key.Enter) runSearch(); };
            var searchButton = Action("Search", runSearch);
            searchButton.Margin = new Thickness(10, 0, 8, 0);
            var surprise = new Button { Content = "🎲  Surprise me", Height = 40, Width = 170, FontSize = 14 };
            surprise.SetResourceReference(StyleProperty, "Launch");
            System.Windows.Automation.AutomationProperties.SetName(surprise, "Surprise me");
            surprise.Click += (s, e) => ShowSurprise();
            var top = Row(search, searchButton, surprise);
            top.Margin = new Thickness(0, 0, 0, 12);
            DockPanel.SetDock(top, Dock.Top);
            dock.Children.Add(top);

            pills = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            DockPanel.SetDock(pills, Dock.Top);
            dock.Children.Add(pills);

            var filters = Row(
                Labeled("Players", Combo("Players", new[] { "Any", "Empty-ish (under 50)", "Small (50–1k)", "Busy (1k–50k)", "Huge (50k+)" }, (int)bucket, i => { bucket = (PlayerBucket)i; finderShown = PageSize; DrawFinder(); })),
                Labeled("Minimum likes", Combo("Finder minimum likes", LikeOptions.Select(v => v == 0 ? "Any" : v + "%+"), Array.IndexOf(LikeOptions, finderLikes), i => { finderLikes = LikeOptions[i]; finderShown = PageSize; DrawFinder(); })),
                Labeled("Sort", Combo("Sort", new[] { "Roblox order", "Most players", "Best rated", "Fewest players" }, (int)sort, i => { sort = (SortMode)i; finderShown = PageSize; DrawFinder(); })));
            filters.Margin = new Thickness(0, 0, 0, 14);
            DockPanel.SetDock(filters, Dock.Top);
            dock.Children.Add(filters);

            finderHost = new Grid();
            finderOverlay = new Grid();
            var layer = new Grid();
            layer.Children.Add(new ScrollViewer { Content = finderHost, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            layer.Children.Add(finderOverlay);
            dock.Children.Add(layer);

            LoadCategories();
            return dock;
        }

        void LoadCategories()
        {
            if (categories != null) { DrawPills(); DrawFinder(); return; }
            if (categoriesLoading) return;
            categoriesLoading = true;
            ShowMessage(finderHost, Loading);
            RunInBackground(() => Client.Categories(), list =>
            {
                categoriesLoading = false;
                categories = list ?? new List<Category>();
                if (categories.Count > 0) Remember(categories.SelectMany(c => c.Games));
                if (category == null && categories.Count > 0) category = categories[0].Id;
                DrawPills();
                DrawFinder();
            });
        }

        void DrawPills()
        {
            if (pills == null || categories == null) return;
            pills.Children.Clear();
            foreach (var c in categories)
            {
                var id = c.Id;
                var pill = new RadioButton { Content = c.Name, GroupName = "categories", IsChecked = searchResults == null && id == category, Margin = new Thickness(0, 0, 6, 6), FontSize = 13 };
                pill.SetResourceReference(StyleProperty, "Pill");
                System.Windows.Automation.AutomationProperties.SetName(pill, c.Name);
                pill.Checked += (s, e) => { category = id; searchResults = null; searchQuery = null; finderShown = PageSize; DrawFinder(); };
                pills.Children.Add(pill);
            }
        }

        void Search(string text)
        {
            var query = (text ?? "").Trim();
            if (query.Length == 0) { searchResults = null; searchQuery = null; DrawPills(); DrawFinder(); return; }
            searchQuery = query;
            ShowMessage(finderHost, "Searching for \"" + query + "\"...");
            RunInBackground(() => Client.Search(query), results =>
            {
                if (searchQuery != query) return;   // a newer search replaced this one
                searchResults = results ?? new List<Game>();
                Remember(searchResults);
                finderShown = PageSize;
                DrawPills();
                DrawFinder();
            });
        }

        List<Game> FinderSource()
        {
            if (searchResults != null) return searchResults;
            if (categories == null) return new List<Game>();
            var c = categories.FirstOrDefault(x => x.Id == category);
            return c == null ? new List<Game>() : c.Games;
        }

        List<Game> FinderResults() { return Rank.Finder(FinderSource(), Settings, bucket, finderLikes, sort); }

        void DrawFinder()
        {
            if (finderHost == null) return;
            if (categories != null && categories.Count == 0 && searchResults == null) { ShowMessage(finderHost, Client.LastError ?? NothingMatches); return; }
            if (searchResults != null && searchResults.Count == 0 && Client.LastError != null) { ShowMessage(finderHost, Client.LastError); return; }
            var results = FinderResults();
            ShowGames(finderHost, results, finderShown, NothingMatches, () => { finderShown += PageSize; DrawFinder(); }, DrawFinder);
            FillShown(results.Take(Math.Min(finderShown, 40)).ToList(), DrawFinder);
        }

        readonly Random surpriseRandom = new Random();

        void ShowSurprise()
        {
            if (finderOverlay == null) return;
            var pick = Rank.Surprise(FinderResults(), surpriseRandom);
            if (pick == null) { Say("Nothing matches these filters."); return; }
            var box = ShowSurpriseCard(pick);
            Motion.Reveal(box, 24, 340, 0);
            // Redraw the same pick once its picture and creator arrive, if it's still on screen.
            if (pick.Creator == null || pick.IconUrl == null)
                RunInBackground(() => { Client.FillDetails(new List<Game> { pick }); return true; }, _ => { if (finderOverlay.Children.Contains(box)) ShowSurpriseCard(pick); });
        }

        Border ShowSurpriseCard(Game pick)
        {
            finderOverlay.Children.Clear();
            var shade = new Border { Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), CornerRadius = new CornerRadius(16) };
            shade.MouseLeftButtonDown += (s, e) => finderOverlay.Children.Clear();
            finderOverlay.Children.Add(shade);
            var card = BigCard(pick, () =>
            {
                if (!Try(() => { if (!Settings.Dismissed.Contains(pick.UniverseId)) Settings.Dismissed.Add(pick.UniverseId); })) return;
                finderOverlay.Children.Clear();
                Say("Got it. It won't show in For You.");
            });
            card.Effect = null;
            var title = new TextBlock { Text = "🎲 Try this one", FontSize = 20, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
            var closeSurprise = Action("Close", () => finderOverlay.Children.Clear());
            System.Windows.Automation.AutomationProperties.SetName(closeSurprise, "Close surprise");
            var buttons = Row(Action("Another", ShowSurprise), closeSurprise);
            buttons.HorizontalAlignment = HorizontalAlignment.Center;
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(title); stack.Children.Add(card); stack.Children.Add(buttons);
            var box = new Border { Child = new Viewbox { Child = stack, StretchDirection = StretchDirection.DownOnly }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10) };
            finderOverlay.Children.Add(box);
            return box;
        }

        // ---------- Saved ----------

        UIElement SavedPage()
        {
            var dock = new DockPanel();
            var header = Header("Saved", Settings.Saved.Count == 0 ? null : Settings.Saved.Count + (Settings.Saved.Count == 1 ? " game you loved." : " games you loved."));
            DockPanel.SetDock(header, Dock.Top);
            dock.Children.Add(header);
            var host = new Grid();
            dock.Children.Add(new ScrollViewer { Content = host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            ShowGames(host, Settings.Saved.ToList(), int.MaxValue, "Nothing saved yet. Tap ♥ on a game in For You and it lands here.", null, () => ShowPage("Saved"));
            return dock;
        }

        // ---------- Blocked ----------

        UIElement BlockedPage()
        {
            var page = new StackPanel();
            page.Children.Add(Header("Blocked", "Games and words you never want to see."));

            var games = new List<UIElement>();
            if (Settings.Blocked.Count == 0) games.Add(Text("No blocked games. Block one from a game's ⋯ menu.", 13, true));
            foreach (var id in Settings.Blocked.ToList())
            {
                var gameId = id;
                Game g;
                var name = known.TryGetValue(id, out g) && g.Name != null ? g.Name.Trim() : "Game " + id;
                var unblock = new Button { Content = "Unblock", Padding = new Thickness(12, 4, 12, 4), VerticalAlignment = VerticalAlignment.Center };
                System.Windows.Automation.AutomationProperties.SetName(unblock, "Unblock " + name);
                unblock.Click += (s, e) => { if (Try(() => Settings.Blocked.Remove(gameId))) { ShowPage("Blocked"); Say("Unblocked " + name + "."); } };
                var line = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                DockPanel.SetDock(unblock, Dock.Right);
                line.Children.Add(unblock);
                line.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                games.Add(line);
            }
            page.Children.Add(Card("Blocked games (" + Settings.Blocked.Count + ")", games.ToArray()));

            var words = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            foreach (var w in Settings.BlockedWords.ToList())
            {
                var word = w;
                words.Children.Add(WordPill(word, () => { if (Try(() => Settings.BlockedWords.Remove(word))) ShowPage("Blocked"); }));
            }
            var box = new TextBox { Width = 240, Margin = new Thickness(0, 6, 8, 0), ToolTip = "Games whose name contains this word are hidden" };
            System.Windows.Automation.AutomationProperties.SetName(box, "Blocked word");
            Action add = () =>
            {
                var word = box.Text.Trim();
                if (word.Length == 0) return;
                if (!Settings.BlockedWords.Any(x => string.Equals(x, word, StringComparison.OrdinalIgnoreCase)) && Try(() => Settings.BlockedWords.Add(word)))
                {
                    ShowPage("Blocked");
                    Say("Games with \"" + word + "\" in their name are now hidden.");
                }
            };
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) add(); };
            page.Children.Add(Card("Blocked words", Text("Hide every game whose name contains one of these words, like \"brainrot\".", 12.5, true), Row(box, Action("Block word", add)), words));

            page.Children.Add(Card("Not for me",
                Text(Settings.Dismissed.Count + " games you skipped with ✕ are hidden from For You.", 12.5, true),
                Action("Clear the list", () => { if (Try(() => Settings.Dismissed.Clear())) { ShowPage("Blocked"); Say("Skipped games can show up in For You again."); } })));
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        // ---------- Settings ----------

        UIElement SettingsPage()
        {
            var page = new StackPanel();
            page.Children.Add(Header("Settings", null));
            var themes = new WrapPanel();
            foreach (var pair in new[] { new[] { "Midnight", "🌙 Midnight" }, new[] { "Dawn", "☀ Dawn" }, new[] { "Sakura", "🌸 Sakura" } })
            {
                var key = pair[0];
                var choice = new RadioButton { Content = pair[1], GroupName = "theme", IsChecked = Settings.Theme == key, Margin = new Thickness(0, 0, 8, 0) };
                choice.SetResourceReference(StyleProperty, "Pill");
                System.Windows.Automation.AutomationProperties.SetName(choice, key);
                choice.Checked += (s, e) => { Motion.Crossfade(shell); if (Try(() => Settings.Theme = key)) ApplyAppearance(); };
                themes.Children.Add(choice);
            }
            page.Children.Add(Card("Theme", themes));
            page.Children.Add(Card("Effects", Switch("Falling petals", Settings.Petals, on => { if (Try(() => Settings.Petals = on)) ApplyAppearance(); })));

            var installed = !sandbox && Installer.IsInstalled;
            page.Children.Add(Card("App",
                Text(installed ? "Sakura Discover is in your Start menu and on your desktop." : "Install Sakura Discover for your account, with Start menu and desktop shortcuts.", 12.5, true),
                Row(Action(installed ? "Update installed app" : "Add to Start menu and desktop", () =>
                {
                    if (sandbox) { Say("Test mode: shortcuts are left alone."); return; }
                    try { Installer.Install(); ShowPage("Settings"); Say("Sakura Discover is installed. Search for it from the Start menu."); }
                    catch (Exception e) { Say("Couldn't install: " + e.Message); }
                }), Action("Open data folder", () =>
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
                    try { Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(settingsFile) + "\""); } catch (Exception) { }
                }))));
            page.Children.Add(Card("About", Text("Sakura Discover uses Roblox's public game listings. It never asks for your Roblox login, and your choices stay on this PC.", 12.5, true)));
            return new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }
    }

    static class Installer
    {
        public static string InstalledExe { get { return Path.Combine(AppPaths.DataDir, "SakuraDiscover.exe"); } }

        static string[] ShortcutFiles()
        {
            return new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Sakura Discover.lnk"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Sakura Discover.lnk")
            };
        }

        public static bool IsInstalled { get { return File.Exists(ShortcutFiles()[0]); } }

        public static void Install()
        {
            var current = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(current, InstalledExe, StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                File.Copy(current, InstalledExe, true);
            }
            foreach (var file in ShortcutFiles()) Shortcuts.Create(file, InstalledExe, AppPaths.DataDir, "Sakura Discover");
        }
    }
}
