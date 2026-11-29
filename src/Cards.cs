// Game pictures, tiles, the ♥ button and stat pills. Pictures download in the background and are cached.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace SakuraDiscover
{
    partial class MainWindow
    {
        static readonly Dictionary<string, BitmapSource> icons = new Dictionary<string, BitmapSource>();

        // Calls done on the UI thread once the picture is ready. A failed download leaves the placeholder.
        void LoadIcon(string url, Action<BitmapSource> done)
        {
            if (string.IsNullOrEmpty(url)) return;
            lock (icons)
            {
                BitmapSource known;
                if (icons.TryGetValue(url, out known)) { done(known); return; }
            }
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    byte[] bytes;
                    using (var web = new System.Net.WebClient()) bytes = web.DownloadData(url);
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 420;
                    image.StreamSource = new MemoryStream(bytes);
                    image.EndInit();
                    image.Freeze();
                    lock (icons) icons[url] = image;
                    Dispatcher.BeginInvoke(new Action(() => done(image)));
                }
                catch (Exception) { }
            });
        }

        static void Open(string url)
        {
            try { Process.Start(url); } catch (Exception) { }
        }

        public static string PlayLink(Game g) { return "roblox://experiences/start?placeId=" + g.RootPlaceId; }
        public static string PageLink(Game g) { return "https://www.roblox.com/games/" + g.RootPlaceId; }

        static string Clean(string name) { return (name ?? "").Trim(); }

        void Play(Game g)
        {
            Open(PlayLink(g));
            Say("Opening " + Clean(g.Name) + " in Roblox...");
        }

        // A rounded picture with a small blossom until the real image fades in.
        Grid Picture(Game g, double size, double radius)
        {
            var grid = new Grid { Width = size, Height = size };
            grid.Clip = new RectangleGeometry(new Rect(0, 0, size, size), radius, radius);
            var back = new Border();
            back.SetResourceReference(Border.BackgroundProperty, "HoverBg");
            grid.Children.Add(back);
            grid.Children.Add(new Image
            {
                Source = new DrawingImage(Art.Blossom(new SolidColorBrush(Color.FromArgb(0x90, 0xFF, 0x8D, 0xC0)), new SolidColorBrush(Color.FromArgb(0x90, 0x3B, 0x23, 0x50)))),
                Width = size * 0.34, Height = size * 0.34
            });
            var real = new Image { Stretch = Stretch.UniformToFill, Opacity = 0 };
            grid.Children.Add(real);
            LoadIcon(g.IconUrl, image =>
            {
                real.Source = image;
                if (Motion.Enabled) real.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(260)));
                else real.Opacity = 1;
            });
            return grid;
        }

        static Border StatPill(string text)
        {
            var pill = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 0), Child = new TextBlock { Text = text, FontSize = 12.5 } };
            pill.SetResourceReference(Border.BackgroundProperty, "HoverBg");
            return pill;
        }

        static string LikesText(Game g) { return g.HasRatings ? (int)Math.Round(g.LikeRatio * 100) + "% 👍" : "No ratings"; }

        // ♥ saves a game; tapping again removes it. It gives a little pop.
        Button Heart(Game g, double size, Action changed)
        {
            var heart = new Button { Width = size, Height = size, FontSize = size * 0.42 };
            heart.SetResourceReference(StyleProperty, "Round");
            heart.SetResourceReference(Control.BackgroundProperty, "PanelBg");
            Action paint = () =>
            {
                var saved = Settings.IsSaved(g.UniverseId);
                heart.Content = saved ? "♥" : "♡";
                if (saved) heart.SetResourceReference(Control.ForegroundProperty, "Accent");
                else heart.SetResourceReference(Control.ForegroundProperty, "TextFg");
                heart.ToolTip = saved ? "Remove from Saved" : "Save";
                System.Windows.Automation.AutomationProperties.SetName(heart, (saved ? "Unsave " : "Save ") + Clean(g.Name));
            };
            paint();
            heart.Click += (s, e) =>
            {
                bool nowSaved = false;
                if (!Try(() => nowSaved = Settings.ToggleSaved(g))) return;
                paint();
                Say(nowSaved ? "Saved ♥" : "Removed from Saved.");
                if (nowSaved && Motion.Enabled)
                {
                    var pop = new ScaleTransform(1, 1, size / 2, size / 2);
                    heart.RenderTransform = pop;
                    var bounce = new DoubleAnimation(1.35, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 4 } };
                    pop.BeginAnimation(ScaleTransform.ScaleXProperty, bounce);
                    pop.BeginAnimation(ScaleTransform.ScaleYProperty, bounce);
                }
                if (changed != null) changed();
            };
            return heart;
        }

        ContextMenu MoreMenu(Game g, Action onChanged)
        {
            var menu = new ContextMenu();
            var page = new MenuItem { Header = "Open game page" };
            page.Click += (s, e) => Open(PageLink(g));
            var notInterested = new MenuItem { Header = "Not interested" };
            notInterested.Click += (s, e) =>
            {
                if (Try(() => { if (!Settings.Dismissed.Contains(g.UniverseId)) Settings.Dismissed.Add(g.UniverseId); })) { Say("Hidden from For You."); onChanged(); }
            };
            var block = new MenuItem { Header = "Block this game" };
            block.Click += (s, e) =>
            {
                if (Try(() => { if (!Settings.Blocked.Contains(g.UniverseId)) Settings.Blocked.Add(g.UniverseId); })) { Say("Blocked. Undo it on the Blocked page."); onChanged(); }
            };
            menu.Items.Add(page);
            menu.Items.Add(notInterested);
            menu.Items.Add(block);
            return menu;
        }

        // A tile for grids: picture with a Play button on hover and ♥, then name, creator and stats.
        FrameworkElement GameCard(Game g, Action onChanged)
        {
            const double size = 190;
            var picture = Picture(g, size, 16);

            var hover = new Grid { Opacity = 0 };
            hover.Children.Add(new Border { Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(0xB0, 0x10, 0x08, 0x18), 90) });
            var play = new Button { Content = "▶", Width = 58, Height = 58, FontSize = 20, Foreground = Brushes.White };
            play.SetResourceReference(StyleProperty, "Round");
            play.SetResourceReference(Control.BackgroundProperty, "AccentGrad");
            play.Click += (s, e) => Play(g);
            System.Windows.Automation.AutomationProperties.SetName(play, "Play " + Clean(g.Name));
            hover.Children.Add(play);
            picture.Children.Add(hover);

            var heart = Heart(g, 36, onChanged);
            heart.HorizontalAlignment = HorizontalAlignment.Right;
            heart.VerticalAlignment = VerticalAlignment.Top;
            heart.Margin = new Thickness(0, 8, 8, 0);
            picture.Children.Add(heart);

            var stack = new StackPanel();
            stack.Children.Add(picture);
            stack.Children.Add(new TextBlock { Text = Clean(g.Name), FontWeight = FontWeights.SemiBold, FontSize = 14.5, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 40, Margin = new Thickness(2, 10, 2, 0), ToolTip = g.Name });
            var creator = new TextBlock { Text = g.Creator ?? " ", FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(2, 1, 2, 0) };
            creator.SetResourceReference(TextBlock.ForegroundProperty, "MutedFg");
            stack.Children.Add(creator);

            var more = new Button { Content = "⋯", Padding = new Thickness(8, 1, 8, 1), ToolTip = "More" };
            System.Windows.Automation.AutomationProperties.SetName(more, "More options for " + Clean(g.Name));
            var menu = MoreMenu(g, onChanged);
            more.ContextMenu = menu;
            more.Click += (s, e) => { menu.PlacementTarget = more; menu.IsOpen = true; };
            var stats = new TextBlock { FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            stats.Inlines.Add(new System.Windows.Documents.Run("● ") { Foreground = new SolidColorBrush(Theme.Hex("#7BE0A0")) });
            stats.Inlines.Add(new System.Windows.Documents.Run(Fmt.Players(g.Players) + "  ·  " + LikesText(g)));
            var bottom = new DockPanel { Margin = new Thickness(2, 6, 0, 0) };
            DockPanel.SetDock(more, Dock.Right);
            bottom.Children.Add(more);
            bottom.Children.Add(stats);
            stack.Children.Add(bottom);

            var tile = new Border { Width = 214, Padding = new Thickness(12), Margin = new Thickness(0, 0, 14, 14), CornerRadius = new CornerRadius(20), Child = stack, Tag = g, ContextMenu = MoreMenu(g, onChanged) };
            tile.SetResourceReference(Border.BackgroundProperty, "PanelBg");
            var scale = new ScaleTransform(1, 1);
            tile.RenderTransformOrigin = new Point(0.5, 0.5);
            tile.RenderTransform = scale;
            tile.MouseEnter += (s, e) => { Lift(scale, 1.03); Fade(hover, 1); };
            tile.MouseLeave += (s, e) => { Lift(scale, 1.0); Fade(hover, 0); };
            return tile;
        }

        static void Fade(UIElement element, double to)
        {
            if (!Motion.Enabled) { element.Opacity = to; return; }
            element.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(180)));
        }

        static void Lift(ScaleTransform scale, double to)
        {
            if (!Motion.Enabled) return;
            var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
        }
    }
}
