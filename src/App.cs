// Program entry and the main window shell: floating pill bar, soft glows, the blurred game backdrop, page host.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: AssemblyTitle("Sakura Discover")]
[assembly: AssemblyProduct("Sakura Discover")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace SakuraDiscover
{
    partial class MainWindow : Window
    {
        public readonly Settings Settings;
        readonly string settingsFile;
        readonly bool sandbox;
        public RobloxClient Client;
        public HashSet<long> Played = new HashSet<long>();

        readonly Canvas petals = new Canvas { IsHitTestVisible = false, ClipToBounds = true, Opacity = 0.55 };
        readonly Canvas glows = new Canvas { IsHitTestVisible = false };
        readonly Ellipse glowPink = new Ellipse { Width = 720, Height = 720 };
        readonly Ellipse glowLavender = new Ellipse { Width = 760, Height = 760 };
        readonly Image backdrop = new Image { Stretch = Stretch.UniformToFill, Opacity = 0, IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 90, RenderingBias = System.Windows.Media.Effects.RenderingBias.Performance } };
        readonly Grid pageHost = new Grid();
        readonly TextBlock status = new TextBlock { FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2), IsHitTestVisible = false };
        readonly Dictionary<string, RadioButton> nav = new Dictionary<string, RadioButton>();
        readonly Grid shell = new Grid();
        readonly Grid layers = new Grid();
        string page = "For You";
        string shownPage;
        bool revealing, closing;
        Rect? restoreBounds;

        // name, label (a glyph for Settings)
        static readonly string[][] Pages =
        {
            new[] { "For You", "For You" }, new[] { "Finder", "Finder" }, new[] { "Saved", "Saved" }, new[] { "Blocked", "Blocked" }, new[] { "Settings", "" }
        };

        public MainWindow(Settings settings, string settingsFile, RobloxClient client, bool sandbox)
        {
            Settings = settings;
            this.settingsFile = settingsFile;
            this.sandbox = sandbox;
            Client = client;
            Title = "Sakura Discover";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = 1180; Height = 820;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");
            FontSize = 13.5;
            UseLayoutRounding = true;
            Icon = Art.Render(Art.Blossom(new SolidColorBrush(Theme.Hex("#FF8DC0")), new SolidColorBrush(Theme.Hex("#3B2350"))), 64, new Rect(1, 1, 62, 62));
            Resources.MergedDictionaries.Add(Theme.Styles());
            SetResourceReference(ForegroundProperty, "TextFg");
            Content = BuildShell();
            ApplyAppearance();
            ShowPage(page);
            Loaded += (s, e) => Motion.Enter(layers);
            StateChanged += (s, e) => { if (WindowState == WindowState.Normal) Motion.Enter(layers); };
            PreviewKeyDown += OnKey;
            if (!sandbox)
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    var played = History.PlayedPlaces(History.DefaultLogsFolder);
                    Dispatcher.BeginInvoke(new Action(() => { Played = played; if (Settings.HidePlayed && page == "For You") DrawForYou(); }));
                });
        }

        // ↑ and ↓ move through the For You feed, unless you're typing.
        void OnKey(object sender, KeyEventArgs e)
        {
            if (page != "For You" || Keyboard.FocusedElement is TextBox) return;
            if (e.Key == Key.Down || e.Key == Key.PageDown) { SwipeNext(); e.Handled = true; }
            else if (e.Key == Key.Up || e.Key == Key.PageUp) { SwipePrevious(); e.Handled = true; }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel || closing || !Motion.Enabled || !IsVisible || WindowState == WindowState.Minimized) return;
            e.Cancel = true;
            closing = true;
            Motion.Exit(layers, Close);
        }

        UIElement BuildShell()
        {
            var frame = new Border { Margin = new Thickness(14), CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1) };
            frame.SetResourceReference(Border.BackgroundProperty, "WindowBg");
            frame.SetResourceReference(Border.BorderBrushProperty, "Line");
            frame.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Opacity = 0.55 };
            shell.Children.Add(layers);
            layers.Children.Add(frame);

            // Everything inside the rounded window, clipped to its corners.
            var inside = new Grid { Margin = new Thickness(15) };
            inside.SizeChanged += (s, e) => inside.Clip = new RectangleGeometry(new Rect(0, 0, inside.ActualWidth, inside.ActualHeight), 21, 21);
            layers.Children.Add(inside);

            Canvas.SetLeft(glowPink, -260); Canvas.SetTop(glowPink, -330);
            Canvas.SetRight(glowLavender, -300); Canvas.SetBottom(glowLavender, -360);
            glows.Children.Add(glowPink);
            glows.Children.Add(glowLavender);
            inside.Children.Add(glows);
            inside.Children.Add(backdrop);
            var shade = new Rectangle { IsHitTestVisible = false };
            shade.SetResourceReference(Shape.FillProperty, "WindowBg");
            shade.Opacity = 0.35;
            inside.Children.Add(shade);
            inside.Children.Add(petals);

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(76) });
            grid.RowDefinitions.Add(new RowDefinition());
            inside.Children.Add(grid);

            var drag = new Border { Background = Brushes.Transparent };
            drag.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            grid.Children.Add(drag);

            var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false };
            brand.Children.Add(Art.Logo(30));
            var word = new TextBlock { FontSize = 18, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            word.Inlines.Add(new System.Windows.Documents.Run("Sakura ") { FontWeight = FontWeights.Light });
            word.Inlines.Add(new System.Windows.Documents.Run("Discover") { FontWeight = FontWeights.Bold });
            brand.Children.Add(word);
            grid.Children.Add(brand);

            var pills = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var entry in Pages)
            {
                var item = new RadioButton { GroupName = "nav", Content = entry[1] };
                if (entry[0] == "Settings") { item.FontFamily = new FontFamily("Segoe MDL2 Assets"); item.FontSize = 15; item.ToolTip = "Settings"; }
                item.SetResourceReference(StyleProperty, "Pill");
                System.Windows.Automation.AutomationProperties.SetName(item, entry[0]);
                var target = entry[0];
                item.Checked += (s, e) => ShowPage(target);
                nav[target] = item;
                pills.Children.Add(item);
            }
            var bar = new Border { CornerRadius = new CornerRadius(21), Padding = new Thickness(4), BorderThickness = new Thickness(1), Child = pills, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            bar.SetResourceReference(Border.BackgroundProperty, "PanelBg");
            bar.SetResourceReference(Border.BorderBrushProperty, "Line");
            grid.Children.Add(bar);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            buttons.Children.Add(WindowButton("", "Minimize", () => Motion.Exit(layers, () => WindowState = WindowState.Minimized)));
            buttons.Children.Add(WindowButton("", "Maximize", ToggleMaximize));
            buttons.Children.Add(WindowButton("", "Close", Close));
            grid.Children.Add(buttons);

            var content = new Grid { Margin = new Thickness(28, 0, 28, 10) };
            content.Children.Add(pageHost);
            status.SetResourceReference(TextBlock.ForegroundProperty, "MutedFg");
            content.Children.Add(status);
            Grid.SetRow(content, 1);
            grid.Children.Add(content);
            return shell;
        }

        Button WindowButton(string glyph, string name, Action action)
        {
            var button = new Button { Content = glyph, ToolTip = name };
            button.SetResourceReference(StyleProperty, "WindowButton");
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            button.Click += (s, e) => action();
            return button;
        }

        void ToggleMaximize()
        {
            if (restoreBounds == null)
            {
                restoreBounds = new Rect(Left, Top, Width, Height);
                var area = SystemParameters.WorkArea;
                Left = area.Left; Top = area.Top; Width = area.Width; Height = area.Height;
            }
            else
            {
                var r = restoreBounds.Value; restoreBounds = null;
                Left = r.Left; Top = r.Top; Width = r.Width; Height = r.Height;
            }
        }

        static Brush Glow(Color c, byte alpha)
        {
            var brush = new RadialGradientBrush();
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, c.R, c.G, c.B), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha / 3), c.R, c.G, c.B), 0.45));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
            return brush;
        }

        public void ApplyAppearance()
        {
            Theme.Apply(Resources, Settings);
            byte strength = (byte)(Settings.Theme == "Dawn" ? 0x60 : 0x70);
            glowPink.Fill = Glow((Color)Resources["AccentColor"], strength);
            glowLavender.Fill = Glow((Color)Resources["Accent2Color"], strength);
            if (Settings.Petals) Art.Petals(petals, Motion.Enabled);
            else petals.Children.Clear();
        }

        // The current game's picture, blurred and huge, behind the For You feed.
        public void SetBackdrop(string url)
        {
            if (string.IsNullOrEmpty(url)) { FadeBackdrop(0); return; }
            LoadIcon(url, image =>
            {
                backdrop.Source = image;
                FadeBackdrop(Settings.Theme == "Dawn" ? 0.28 : 0.42);
            });
        }

        void FadeBackdrop(double to)
        {
            if (!Motion.Enabled) { backdrop.Opacity = to; return; }
            backdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(500)) { EasingFunction = new CubicEase() });
        }

        public void ShowPage(string name)
        {
            page = name;
            if (nav[name].IsChecked != true) { nav[name].IsChecked = true; return; }
            status.Text = "";
            pageHost.Children.Clear();
            revealing = name != shownPage;
            shownPage = name;
            if (name != "For You") FadeBackdrop(0);
            var built = BuildPage(name);
            pageHost.Children.Add(built);
            if (revealing && name != "For You") Motion.Reveal(built, 14, 320, 0);
            revealing = false;
        }

        UIElement BuildPage(string name)
        {
            switch (name)
            {
                case "Finder": return FinderPage();
                case "Saved": return SavedPage();
                case "Blocked": return BlockedPage();
                case "Settings": return SettingsPage();
                default: return ForYouPage();
            }
        }

        public void Say(string message)
        {
            status.Text = message ?? "";
            if (!string.IsNullOrEmpty(message)) Motion.Reveal(status, 4, 220, 0);
        }

        // Runs a change to the user's choices, saving on success and showing the reason on failure.
        public bool Try(Action change)
        {
            try { change(); Settings.Save(settingsFile); return true; }
            catch (Exception e) { Say(e.Message); return false; }
        }

        // Test mode only: saves a picture of every page after letting background loading finish.
        public void RenderPages(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (var entry in Pages)
            {
                ShowPage(entry[0]);
                var until = DateTime.UtcNow.AddSeconds(3);
                while (DateTime.UtcNow < until)
                {
                    Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));
                    System.Threading.Thread.Sleep(50);
                }
                UpdateLayout();
                var target = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
                target.Render((FrameworkElement)Content);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(target));
                using (var file = File.Create(System.IO.Path.Combine(folder, entry[0].Replace(" ", "") + "-" + Settings.Theme + ".png"))) encoder.Save(file);
            }
        }
    }

    static class Program
    {
        static string Option(string[] args, string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        // Test mode answers from the saved Roblox replies next to the exe instead of the internet.
        static RobloxClient SampleClient()
        {
            var folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "samples");
            return new RobloxClient(url =>
            {
                if (url.Contains("get-sorts")) return File.ReadAllText(System.IO.Path.Combine(folder, "sorts.json")).Replace("\"nextSortsPageToken\"", "\"unusedToken\"");
                if (url.Contains("omni-search")) return File.ReadAllText(System.IO.Path.Combine(folder, "search.json"));
                if (url.Contains("games.roblox.com")) return File.ReadAllText(System.IO.Path.Combine(folder, "games.json"));
                if (url.Contains("thumbnails")) return File.ReadAllText(System.IO.Path.Combine(folder, "icons.json"));
                return "{}";
            }, () => DateTime.UtcNow);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                var iconPath = Option(args, "--make-icon");
                if (iconPath != null) { IconFile.Write(iconPath); return 0; }

                var sandbox = Option(args, "--sandbox");
                var settingsFile = sandbox == null ? AppPaths.SettingsFile : System.IO.Path.Combine(sandbox, "data", "settings.json");
                if (args.Contains("--install")) { if (sandbox != null) return 1; Installer.Install(); return 0; }

                var app = new Application();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    // Test mode prints the error and exits, so automated checks never hang on a dialog.
                    if (sandbox != null) { Console.Error.WriteLine(e.Exception.ToString()); Environment.Exit(2); }
                    MessageBox.Show("Something went wrong: " + e.Exception.Message, "Sakura Discover", MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };
                var render = Option(args, "--render");
                if (render != null) Motion.Enabled = false;
                var window = new MainWindow(Settings.Load(settingsFile), settingsFile, sandbox == null ? RobloxClient.Web() : SampleClient(), sandbox != null);
                if (render != null && sandbox != null)
                {
                    window.Show();
                    window.RenderPages(render);
                    window.Close();
                    return 0;
                }
                app.Run(window);
                return 0;
            }
            catch (Exception e)
            {
                if (args.Contains("--sandbox")) Console.Error.WriteLine(e.ToString());
                else MessageBox.Show("Sakura Discover couldn't start: " + e.Message, "Sakura Discover", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }

    static class IconFile
    {
        public static void Write(string path)
        {
            // Discover's icon: the blossom in pink with a lavender heart.
            var drawing = Art.Blossom(new SolidColorBrush(Theme.Hex("#FF8DC0")), new SolidColorBrush(Theme.Hex("#3B2350")));
            var sizes = new[] { 16, 32, 48, 256 };
            var images = sizes.Select(size =>
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(Art.Render(drawing, size, new Rect(0, 0, size, size))));
                using (var memory = new MemoryStream()) { encoder.Save(memory); return memory.ToArray(); }
            }).ToList();
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
                var offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    var side = (byte)(sizes[i] == 256 ? 0 : sizes[i]);
                    writer.Write(side); writer.Write(side); writer.Write((byte)0); writer.Write((byte)0);
                    writer.Write((short)1); writer.Write((short)32);
                    writer.Write(images[i].Length); writer.Write(offset);
                    offset += images[i].Length;
                }
                foreach (var image in images) writer.Write(image);
            }
        }
    }
}
