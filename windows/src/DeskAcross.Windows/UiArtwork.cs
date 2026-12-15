using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using DeskAcross.Core;

namespace DeskAcross.Windows;

internal static class UiArtwork
{
    private const string LogoResourceName = "DeskAcross.Windows.Assets.logo.png";

    public static UIElement LoadLogo(double size)
    {
        try
        {
            using var stream = typeof(UiArtwork).Assembly.GetManifestResourceStream(LogoResourceName);
            if (stream is not null)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                var image = new Image
                {
                    Source = bitmap,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform
                };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                return image;
            }
        }
        catch { }

        var fallback = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.24),
            Child = UiTheme.Glyph("\uE8EA", size * 0.5)
        };
        fallback.SetResourceReference(Border.BackgroundProperty, "DeskBrandBrush");
        return fallback;
    }

    public static FrameworkElement CreateStageMonitor(Edge activeEdge, bool isDark)
    {
        var canvas = new Canvas { Width = 96, Height = 64 };
        var frameFill = UiTheme.Freeze(isDark ? Color.FromRgb(49, 56, 70) : Color.FromRgb(255, 255, 255));
        var frameStroke = UiTheme.Freeze(isDark ? Color.FromRgb(84, 95, 117) : Color.FromRgb(186, 197, 214));
        var screenBrush = FreezeGradient(
            isDark ? Color.FromRgb(22, 36, 66) : Color.FromRgb(30, 58, 114),
            isDark ? Color.FromRgb(15, 62, 86) : Color.FromRgb(22, 101, 146));

        var frame = new Rectangle { Width = 84, Height = 50, RadiusX = 6, RadiusY = 6, Fill = frameFill, Stroke = frameStroke, StrokeThickness = 1.5 };
        Canvas.SetLeft(frame, 6); Canvas.SetTop(frame, 3);
        canvas.Children.Add(frame);

        var screen = new Rectangle { Width = 74, Height = 40, RadiusX = 3, RadiusY = 3, Fill = screenBrush };
        Canvas.SetLeft(screen, 11); Canvas.SetTop(screen, 8);
        canvas.Children.Add(screen);

        var taskbar = new Rectangle { Width = 44, Height = 3, RadiusX = 1.5, RadiusY = 1.5, Fill = UiTheme.Freeze(Color.FromArgb(140, 255, 255, 255)) };
        Canvas.SetLeft(taskbar, 26); Canvas.SetTop(taskbar, 43);
        canvas.Children.Add(taskbar);

        var neck = new Rectangle { Width = 10, Height = 6, Fill = frameStroke };
        Canvas.SetLeft(neck, 43); Canvas.SetTop(neck, 53);
        canvas.Children.Add(neck);

        var stand = new Rectangle { Width = 34, Height = 4, RadiusX = 2, RadiusY = 2, Fill = frameStroke };
        Canvas.SetLeft(stand, 31); Canvas.SetTop(stand, 58);
        canvas.Children.Add(stand);

        var edgeGlow = FreezeGradient(Color.FromRgb(24, 197, 194), Color.FromRgb(36, 99, 235));
        var seam = activeEdge switch
        {
            Edge.Left => Placed(new Rectangle { Width = 4, Height = 42, RadiusX = 2, RadiusY = 2, Fill = edgeGlow }, 4, 7),
            Edge.Right => Placed(new Rectangle { Width = 4, Height = 42, RadiusX = 2, RadiusY = 2, Fill = edgeGlow }, 88, 7),
            Edge.Top => Placed(new Rectangle { Width = 74, Height = 4, RadiusX = 2, RadiusY = 2, Fill = edgeGlow }, 11, 1),
            _ => Placed(new Rectangle { Width = 74, Height = 4, RadiusX = 2, RadiusY = 2, Fill = edgeGlow }, 11, 51)
        };
        canvas.Children.Add(seam);

        return new Viewbox { Width = 88, Height = 58, Stretch = Stretch.Uniform, Child = canvas };
    }

    public static FrameworkElement CreateStagePhone(bool isDark)
    {
        var canvas = new Canvas { Width = 36, Height = 58 };
        var bodyFill = UiTheme.Freeze(isDark ? Color.FromRgb(49, 56, 70) : Color.FromRgb(255, 255, 255));
        var bodyStroke = UiTheme.Freeze(Color.FromRgb(24, 197, 194));
        var screenBrush = FreezeGradient(Color.FromRgb(24, 62, 118), Color.FromRgb(18, 128, 148));

        var body = new Rectangle { Width = 32, Height = 54, RadiusX = 7, RadiusY = 7, Fill = bodyFill, Stroke = bodyStroke, StrokeThickness = 1.8 };
        Canvas.SetLeft(body, 2); Canvas.SetTop(body, 2);
        canvas.Children.Add(body);

        var screen = new Rectangle { Width = 24, Height = 44, RadiusX = 4, RadiusY = 4, Fill = screenBrush };
        Canvas.SetLeft(screen, 6); Canvas.SetTop(screen, 7);
        canvas.Children.Add(screen);

        var speaker = new Rectangle { Width = 8, Height = 1.8, RadiusX = 0.9, RadiusY = 0.9, Fill = UiTheme.Freeze(Color.FromArgb(140, 148, 163, 184)) };
        Canvas.SetLeft(speaker, 14); Canvas.SetTop(speaker, 4);
        canvas.Children.Add(speaker);

        var cursor = ArrowPath(Color.FromRgb(255, 255, 255), Color.FromRgb(15, 23, 42), 0.72);
        Canvas.SetLeft(cursor, 13); Canvas.SetTop(cursor, 21);
        canvas.Children.Add(cursor);

        return new Viewbox { Width = 30, Height = 48, Stretch = Stretch.Uniform, Child = canvas };
    }

    public static FrameworkElement CreateCrossingArrow(Edge edge)
    {
        string glyph = edge switch
        {
            Edge.Left => "\uE72B",
            Edge.Right => "\uE72A",
            Edge.Top => "\uE74A",
            _ => "\uE74B"
        };
        var icon = UiTheme.Glyph(glyph, 13, "DeskBrandAccent");
        icon.Margin = new Thickness(2);
        return icon;
    }

    private static UIElement Placed(UIElement element, double left, double top)
    {
        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
        return element;
    }

    private static LinearGradientBrush FreezeGradient(Color start, Color end)
    {
        var brush = new LinearGradientBrush(start, end, new Point(0, 0), new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static System.Windows.Shapes.Path ArrowPath(Color fillColor, Color strokeColor, double scale = 1.0)
    {
        var geometry = Geometry.Parse("M 0,0 L 0,16 L 4.2,12.2 L 7.2,18.8 L 9.8,17.6 L 6.8,11 L 12.2,11 Z");
        return new System.Windows.Shapes.Path
        {
            Data = geometry,
            Fill = UiTheme.Freeze(fillColor),
            Stroke = UiTheme.Freeze(strokeColor),
            StrokeThickness = 1.2,
            StrokeLineJoin = PenLineJoin.Round,
            RenderTransform = new ScaleTransform(scale, scale)
        };
    }

    internal sealed class ConnectionHeroGraphic : Border
    {
        private readonly Rectangle pcBezel, pcScreen, pcNeck, pcStand;
        private readonly Rectangle phoneBezel, phoneScreen, phoneGlow, screenBadge;
        private readonly Line bridgeTrack, bridgeSignal;
        private readonly Ellipse bridgeHub;
        private readonly TextBlock hubGlyph, screenGlyph;
        private readonly System.Windows.Shapes.Path cursorArrow;

        public ConnectionHeroGraphic()
        {
            Width = 248;
            Height = 88;
            VerticalAlignment = VerticalAlignment.Center;

            var canvas = new Canvas { Width = 340, Height = 120 };

            // Ambient soft glow under bridge
            var ambient = new Ellipse
            {
                Width = 140,
                Height = 64,
                Fill = FreezeGradient(Color.FromArgb(24, 24, 197, 194), Color.FromArgb(16, 36, 99, 235))
            };
            Canvas.SetLeft(ambient, 100); Canvas.SetTop(ambient, 28);
            canvas.Children.Add(ambient);

            // PC monitor
            pcBezel = new Rectangle { Width = 114, Height = 72, RadiusX = 9, RadiusY = 9, StrokeThickness = 1.8 };
            Canvas.SetLeft(pcBezel, 14); Canvas.SetTop(pcBezel, 16);
            canvas.Children.Add(pcBezel);

            pcScreen = new Rectangle { Width = 100, Height = 58, RadiusX = 5, RadiusY = 5, Fill = FreezeGradient(Color.FromRgb(25, 48, 96), Color.FromRgb(20, 96, 138)) };
            Canvas.SetLeft(pcScreen, 21); Canvas.SetTop(pcScreen, 23);
            canvas.Children.Add(pcScreen);

            // Subtle Windows 11 wallpaper tiles on PC screen
            var tileAccent = UiTheme.Freeze(Color.FromArgb(65, 56, 189, 248));
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 2; c++)
                {
                    var sq = new Rectangle { Width = 8, Height = 8, RadiusX = 1.5, RadiusY = 1.5, Fill = tileAccent };
                    Canvas.SetLeft(sq, 62 + c * 10); Canvas.SetTop(sq, 41 + r * 10);
                    canvas.Children.Add(sq);
                }
            var taskbar = new Rectangle { Width = 54, Height = 4, RadiusX = 2, RadiusY = 2, Fill = UiTheme.Freeze(Color.FromArgb(130, 255, 255, 255)) };
            Canvas.SetLeft(taskbar, 44); Canvas.SetTop(taskbar, 73);
            canvas.Children.Add(taskbar);

            pcNeck = new Rectangle { Width = 14, Height = 10 };
            Canvas.SetLeft(pcNeck, 64); Canvas.SetTop(pcNeck, 88);
            canvas.Children.Add(pcNeck);

            pcStand = new Rectangle { Width = 46, Height = 6, RadiusX = 3, RadiusY = 3 };
            Canvas.SetLeft(pcStand, 48); Canvas.SetTop(pcStand, 97);
            canvas.Children.Add(pcStand);

            // Signal bridge
            bridgeTrack = new Line { X1 = 134, Y1 = 54, X2 = 248, Y2 = 54, StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            canvas.Children.Add(bridgeTrack);

            bridgeSignal = new Line
            {
                X1 = 134, Y1 = 54, X2 = 248, Y2 = 54,
                StrokeThickness = 2.8,
                StrokeDashArray = new DoubleCollection { 4, 4 },
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(bridgeSignal);

            bridgeHub = new Ellipse { Width = 36, Height = 36, StrokeThickness = 2 };
            Canvas.SetLeft(bridgeHub, 173); Canvas.SetTop(bridgeHub, 36);
            canvas.Children.Add(bridgeHub);

            hubGlyph = UiTheme.Glyph("\uECF0", 15);
            var hubIconHost = new Border { Width = 36, Height = 36, Child = hubGlyph };
            Canvas.SetLeft(hubIconHost, 173); Canvas.SetTop(hubIconHost, 36);
            canvas.Children.Add(hubIconHost);

            // Phone glow halo (for Remote / Active state)
            phoneGlow = new Rectangle { Width = 68, Height = 102, RadiusX = 16, RadiusY = 16, Opacity = 0, StrokeThickness = 3 };
            Canvas.SetLeft(phoneGlow, 250); Canvas.SetTop(phoneGlow, 9);
            canvas.Children.Add(phoneGlow);

            // Android smartphone
            phoneBezel = new Rectangle { Width = 58, Height = 92, RadiusX = 12, RadiusY = 12, StrokeThickness = 1.8 };
            Canvas.SetLeft(phoneBezel, 255); Canvas.SetTop(phoneBezel, 14);
            canvas.Children.Add(phoneBezel);

            phoneScreen = new Rectangle { Width = 46, Height = 76, RadiusX = 7, RadiusY = 7, Fill = FreezeGradient(Color.FromRgb(21, 44, 88), Color.FromRgb(16, 108, 128)) };
            Canvas.SetLeft(phoneScreen, 261); Canvas.SetTop(phoneScreen, 22);
            canvas.Children.Add(phoneScreen);

            var speaker = new Rectangle { Width = 14, Height = 2.5, RadiusX = 1.25, RadiusY = 1.25, Fill = UiTheme.Freeze(Color.FromArgb(150, 148, 163, 184)) };
            Canvas.SetLeft(speaker, 277); Canvas.SetTop(speaker, 17.5);
            canvas.Children.Add(speaker);

            // App card hints inside phone screen
            var appCard1 = new Rectangle { Width = 34, Height = 13, RadiusX = 3, RadiusY = 3, Fill = UiTheme.Freeze(Color.FromArgb(50, 255, 255, 255)) };
            Canvas.SetLeft(appCard1, 267); Canvas.SetTop(appCard1, 30);
            canvas.Children.Add(appCard1);
            var appCard2 = new Rectangle { Width = 34, Height = 22, RadiusX = 3, RadiusY = 3, Fill = UiTheme.Freeze(Color.FromArgb(35, 255, 255, 255)) };
            Canvas.SetLeft(appCard2, 267); Canvas.SetTop(appCard2, 47);
            canvas.Children.Add(appCard2);

            var gestureBar = new Rectangle { Width = 18, Height = 2.5, RadiusX = 1.25, RadiusY = 1.25, Fill = UiTheme.Freeze(Color.FromArgb(160, 255, 255, 255)) };
            Canvas.SetLeft(gestureBar, 275); Canvas.SetTop(gestureBar, 92);
            canvas.Children.Add(gestureBar);

            cursorArrow = ArrowPath(Color.FromRgb(255, 255, 255), Color.FromRgb(15, 23, 42), 1.0);
            Canvas.SetLeft(cursorArrow, 281); Canvas.SetTop(cursorArrow, 50);
            canvas.Children.Add(cursorArrow);

            // Phone screen mirror mini badge
            screenBadge = new Rectangle { Width = 22, Height = 22, RadiusX = 11, RadiusY = 11, Fill = UiTheme.Freeze(Color.FromRgb(29, 130, 230)), Visibility = Visibility.Collapsed };
            Canvas.SetLeft(screenBadge, 297); Canvas.SetTop(screenBadge, 8);
            canvas.Children.Add(screenBadge);
            screenGlyph = UiTheme.Glyph("\uE7F4", 11);
            screenGlyph.Foreground = Brushes.White;
            var screenIconHost = new Border { Width = 22, Height = 22, Visibility = Visibility.Collapsed, Child = screenGlyph };
            Canvas.SetLeft(screenIconHost, 297); Canvas.SetTop(screenIconHost, 8);
            canvas.Children.Add(screenIconHost);
            screenBadge.Tag = screenIconHost;

            Child = new Viewbox { Stretch = Stretch.Uniform, Child = canvas };
        }

        public void Update(ConnectionVisualState state, bool wireless, bool remote, bool phoneScreenOpen, bool isDark)
        {
            var bodyFill = UiTheme.Freeze(isDark ? Color.FromRgb(44, 50, 62) : Color.FromRgb(255, 255, 255));
            var neutralStroke = UiTheme.Freeze(isDark ? Color.FromRgb(82, 92, 112) : Color.FromRgb(186, 197, 214));
            var trackBrush = UiTheme.Freeze(isDark ? Color.FromRgb(54, 62, 76) : Color.FromRgb(215, 223, 234));
            var standFill = UiTheme.Freeze(isDark ? Color.FromRgb(74, 82, 98) : Color.FromRgb(196, 206, 220));

            pcBezel.Fill = bodyFill;
            pcBezel.Stroke = neutralStroke;
            pcNeck.Fill = standFill;
            pcStand.Fill = standFill;
            phoneBezel.Fill = bodyFill;
            bridgeTrack.Stroke = trackBrush;
            bridgeHub.Fill = bodyFill;

            Color accent = state switch
            {
                ConnectionVisualState.Remote => Color.FromRgb(24, 197, 194),
                ConnectionVisualState.Connected => Color.FromRgb(16, 185, 129),
                ConnectionVisualState.Connecting => Color.FromRgb(56, 189, 248),
                ConnectionVisualState.Warning => Color.FromRgb(245, 158, 11),
                ConnectionVisualState.Error => Color.FromRgb(239, 68, 68),
                _ => isDark ? Color.FromRgb(100, 116, 139) : Color.FromRgb(148, 163, 184)
            };

            var accentBrush = UiTheme.Freeze(accent);
            bridgeSignal.Stroke = accentBrush;
            bridgeSignal.Opacity = state == ConnectionVisualState.Disconnected ? 0.35 : 1.0;
            bridgeHub.Stroke = accentBrush;
            hubGlyph.Foreground = accentBrush;
            hubGlyph.Text = state switch
            {
                ConnectionVisualState.Error => "\uEA39",
                ConnectionVisualState.Warning => "\uE7BA",
                _ => wireless ? "\uE701" : "\uECF0"
            };

            phoneBezel.Stroke = state is ConnectionVisualState.Connected or ConnectionVisualState.Remote or ConnectionVisualState.Warning
                ? accentBrush
                : neutralStroke;

            phoneGlow.Stroke = accentBrush;
            phoneGlow.Opacity = remote ? 0.55 : state == ConnectionVisualState.Connected ? 0.22 : 0.0;

            cursorArrow.Visibility = state is ConnectionVisualState.Connected or ConnectionVisualState.Remote
                ? Visibility.Visible
                : Visibility.Collapsed;
            cursorArrow.Opacity = remote ? 1.0 : 0.45;

            var badgeVisibility = phoneScreenOpen ? Visibility.Visible : Visibility.Collapsed;
            screenBadge.Visibility = badgeVisibility;
            if (screenBadge.Tag is UIElement host) host.Visibility = badgeVisibility;
        }
    }
}
