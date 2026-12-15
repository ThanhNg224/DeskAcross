using System.Windows.Media;
using System.Windows.Media.Animation;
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
        fallback.SetResourceReference(Border.BackgroundProperty, "DeskBrandAccent");
        return fallback;
    }

    public static FrameworkElement CreateStageMonitor(Edge activeEdge, bool isDark)
    {
        var canvas = new Canvas { Width = 96, Height = 64 };
        var frameFill = UiTheme.Freeze(isDark ? Color.FromRgb(45, 45, 45) : Color.FromRgb(255, 255, 255));
        var frameStroke = UiTheme.Freeze(isDark ? Color.FromRgb(78, 78, 78) : Color.FromRgb(204, 210, 219));
        var standFill = UiTheme.Freeze(isDark ? Color.FromRgb(86, 86, 86) : Color.FromRgb(186, 194, 205));
        var screenBrush = FreezeGradient(
            isDark ? Color.FromRgb(29, 41, 57) : Color.FromRgb(36, 52, 76),
            isDark ? Color.FromRgb(36, 52, 77) : Color.FromRgb(45, 68, 98));

        var frame = new Rectangle { Width = 84, Height = 50, RadiusX = 6, RadiusY = 6, Fill = frameFill, Stroke = frameStroke, StrokeThickness = 1.25 };
        Canvas.SetLeft(frame, 6); Canvas.SetTop(frame, 3);
        canvas.Children.Add(frame);

        var screen = new Rectangle { Width = 74, Height = 40, RadiusX = 3, RadiusY = 3, Fill = screenBrush };
        Canvas.SetLeft(screen, 11); Canvas.SetTop(screen, 8);
        canvas.Children.Add(screen);

        var taskbar = new Rectangle { Width = 38, Height = 2.5, RadiusX = 1.25, RadiusY = 1.25, Fill = UiTheme.Freeze(Color.FromArgb(115, 255, 255, 255)) };
        Canvas.SetLeft(taskbar, 29); Canvas.SetTop(taskbar, 43);
        canvas.Children.Add(taskbar);

        var neck = new Rectangle { Width = 10, Height = 6, Fill = standFill };
        Canvas.SetLeft(neck, 43); Canvas.SetTop(neck, 53);
        canvas.Children.Add(neck);

        var stand = new Rectangle { Width = 32, Height = 3.5, RadiusX = 1.75, RadiusY = 1.75, Fill = standFill };
        Canvas.SetLeft(stand, 32); Canvas.SetTop(stand, 58);
        canvas.Children.Add(stand);

        var edgeAccent = UiTheme.Freeze(isDark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192));
        var seam = activeEdge switch
        {
            Edge.Left => Placed(new Rectangle { Width = 3.5, Height = 40, RadiusX = 1.75, RadiusY = 1.75, Fill = edgeAccent }, 4.25, 8),
            Edge.Right => Placed(new Rectangle { Width = 3.5, Height = 40, RadiusX = 1.75, RadiusY = 1.75, Fill = edgeAccent }, 88.25, 8),
            Edge.Top => Placed(new Rectangle { Width = 74, Height = 3.5, RadiusX = 1.75, RadiusY = 1.75, Fill = edgeAccent }, 11, 1.25),
            _ => Placed(new Rectangle { Width = 74, Height = 3.5, RadiusX = 1.75, RadiusY = 1.75, Fill = edgeAccent }, 11, 51.25)
        };
        canvas.Children.Add(seam);

        return new Viewbox { Width = 86, Height = 58, Stretch = Stretch.Uniform, Child = canvas };
    }

    public static FrameworkElement CreateStagePhone(bool isDark)
    {
        var canvas = new Canvas { Width = 36, Height = 58 };
        var bodyFill = UiTheme.Freeze(isDark ? Color.FromRgb(45, 45, 45) : Color.FromRgb(255, 255, 255));
        var bodyStroke = UiTheme.Freeze(isDark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192));
        var screenBrush = FreezeGradient(
            isDark ? Color.FromRgb(29, 41, 57) : Color.FromRgb(36, 52, 76),
            isDark ? Color.FromRgb(36, 52, 77) : Color.FromRgb(45, 68, 98));

        var body = new Rectangle { Width = 32, Height = 54, RadiusX = 6.5, RadiusY = 6.5, Fill = bodyFill, Stroke = bodyStroke, StrokeThickness = 1.5 };
        Canvas.SetLeft(body, 2); Canvas.SetTop(body, 2);
        canvas.Children.Add(body);

        var screen = new Rectangle { Width = 24, Height = 44, RadiusX = 3.5, RadiusY = 3.5, Fill = screenBrush };
        Canvas.SetLeft(screen, 6); Canvas.SetTop(screen, 7);
        canvas.Children.Add(screen);

        var speaker = new Rectangle { Width = 8, Height = 1.6, RadiusX = 0.8, RadiusY = 0.8, Fill = UiTheme.Freeze(Color.FromArgb(140, 156, 163, 175)) };
        Canvas.SetLeft(speaker, 14); Canvas.SetTop(speaker, 4);
        canvas.Children.Add(speaker);

        var cursor = ArrowPath(Color.FromRgb(255, 255, 255), Color.FromRgb(20, 20, 20), 0.72);
        Canvas.SetLeft(cursor, 13); Canvas.SetTop(cursor, 22);
        canvas.Children.Add(cursor);

        return new Viewbox { Width = 28, Height = 46, Stretch = Stretch.Uniform, Child = canvas };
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
        var icon = UiTheme.Glyph(glyph, 12, "DeskBrandAccent");
        icon.Margin = new Thickness(3);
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
            StrokeThickness = 1.15,
            StrokeLineJoin = PenLineJoin.Round,
            RenderTransform = new ScaleTransform(scale, scale)
        };
    }

    internal sealed class ConnectionHeroGraphic : Border
    {
        private readonly Rectangle pcBezel, pcScreen, pcNeck, pcStand;
        private readonly Rectangle phoneBezel, phoneScreen, screenBadge;
        private readonly Line bridgeTrack, bridgeSignal;
        private readonly Ellipse bridgeHub;
        private readonly TextBlock hubGlyph, screenGlyph;
        private readonly Border screenIconHost;
        private readonly System.Windows.Shapes.Path cursorArrow;
        private readonly TranslateTransform cursorSway = new();
        private ConnectionVisualState lastState;

        public ConnectionHeroGraphic()
        {
            Width = 228;
            Height = 80;
            VerticalAlignment = VerticalAlignment.Center;

            var canvas = new Canvas { Width = 330, Height = 116 };

            // Desktop monitor (matte schematic)
            pcBezel = new Rectangle { Width = 112, Height = 70, RadiusX = 8, RadiusY = 8, StrokeThickness = 1.4 };
            Canvas.SetLeft(pcBezel, 14); Canvas.SetTop(pcBezel, 16);
            canvas.Children.Add(pcBezel);

            pcScreen = new Rectangle { Width = 100, Height = 58, RadiusX = 4.5, RadiusY = 4.5 };
            Canvas.SetLeft(pcScreen, 20); Canvas.SetTop(pcScreen, 22);
            canvas.Children.Add(pcScreen);

            var taskbar = new Rectangle { Width = 46, Height = 3, RadiusX = 1.5, RadiusY = 1.5, Fill = UiTheme.Freeze(Color.FromArgb(110, 255, 255, 255)) };
            Canvas.SetLeft(taskbar, 47); Canvas.SetTop(taskbar, 72);
            canvas.Children.Add(taskbar);

            pcNeck = new Rectangle { Width = 12, Height = 9 };
            Canvas.SetLeft(pcNeck, 64); Canvas.SetTop(pcNeck, 86);
            canvas.Children.Add(pcNeck);

            pcStand = new Rectangle { Width = 42, Height = 4.5, RadiusX = 2.25, RadiusY = 2.25 };
            Canvas.SetLeft(pcStand, 49); Canvas.SetTop(pcStand, 95);
            canvas.Children.Add(pcStand);

            // Refined signal bridge
            bridgeTrack = new Line { X1 = 132, Y1 = 53, X2 = 246, Y2 = 53, StrokeThickness = 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            canvas.Children.Add(bridgeTrack);

            bridgeSignal = new Line
            {
                X1 = 132, Y1 = 53, X2 = 246, Y2 = 53,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 4 },
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(bridgeSignal);

            bridgeHub = new Ellipse { Width = 32, Height = 32, StrokeThickness = 1.5 };
            Canvas.SetLeft(bridgeHub, 173); Canvas.SetTop(bridgeHub, 37);
            canvas.Children.Add(bridgeHub);

            hubGlyph = UiTheme.Glyph("\uECF0", 13.5);
            var hubIconHost = new Border { Width = 32, Height = 32, Child = hubGlyph };
            Canvas.SetLeft(hubIconHost, 173); Canvas.SetTop(hubIconHost, 37);
            canvas.Children.Add(hubIconHost);

            // Android smartphone (clean schematic)
            phoneBezel = new Rectangle { Width = 54, Height = 88, RadiusX = 11, RadiusY = 11, StrokeThickness = 1.4 };
            Canvas.SetLeft(phoneBezel, 252); Canvas.SetTop(phoneBezel, 14);
            canvas.Children.Add(phoneBezel);

            phoneScreen = new Rectangle { Width = 44, Height = 74, RadiusX = 6.5, RadiusY = 6.5 };
            Canvas.SetLeft(phoneScreen, 257); Canvas.SetTop(phoneScreen, 21);
            canvas.Children.Add(phoneScreen);

            var speaker = new Rectangle { Width = 12, Height = 2, RadiusX = 1, RadiusY = 1, Fill = UiTheme.Freeze(Color.FromArgb(135, 156, 163, 175)) };
            Canvas.SetLeft(speaker, 273); Canvas.SetTop(speaker, 17);
            canvas.Children.Add(speaker);

            var gestureBar = new Rectangle { Width = 16, Height = 2.2, RadiusX = 1.1, RadiusY = 1.1, Fill = UiTheme.Freeze(Color.FromArgb(135, 255, 255, 255)) };
            Canvas.SetLeft(gestureBar, 271); Canvas.SetTop(gestureBar, 89);
            canvas.Children.Add(gestureBar);

            cursorArrow = ArrowPath(Color.FromRgb(255, 255, 255), Color.FromRgb(20, 20, 20), 0.96);
            var group = new TransformGroup();
            group.Children.Add(cursorArrow.RenderTransform);
            group.Children.Add(cursorSway);
            cursorArrow.RenderTransform = group;
            Canvas.SetLeft(cursorArrow, 274); Canvas.SetTop(cursorArrow, 48);
            canvas.Children.Add(cursorArrow);

            screenBadge = new Rectangle { Width = 20, Height = 20, RadiusX = 10, RadiusY = 10, Visibility = Visibility.Collapsed };
            Canvas.SetLeft(screenBadge, 294); Canvas.SetTop(screenBadge, 8);
            canvas.Children.Add(screenBadge);
            screenGlyph = UiTheme.Glyph("\uE7F4", 10);
            screenGlyph.Foreground = Brushes.White;
            screenIconHost = new Border { Width = 20, Height = 20, Visibility = Visibility.Collapsed, Child = screenGlyph };
            Canvas.SetLeft(screenIconHost, 294); Canvas.SetTop(screenIconHost, 8);
            canvas.Children.Add(screenIconHost);

            Child = new Viewbox { Stretch = Stretch.Uniform, Child = canvas };
            Loaded += (_, _) => ApplyAnimations();
            Unloaded += (_, _) => StopAnimations();
        }

        private void ApplyAnimations()
        {
            if (!IsLoaded || SystemParameters.HighContrast) { StopAnimations(); return; }
            if (lastState is ConnectionVisualState.Connected or ConnectionVisualState.Remote)
                bridgeSignal.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(850)) { RepeatBehavior = RepeatBehavior.Forever });
            else
                bridgeSignal.BeginAnimation(Shape.StrokeDashOffsetProperty, null);

            if (lastState == ConnectionVisualState.Connecting)
                bridgeHub.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.45, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
            else
                bridgeHub.BeginAnimation(OpacityProperty, null);

            if (lastState == ConnectionVisualState.Remote)
                cursorSway.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, 5, TimeSpan.FromMilliseconds(1200))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
            else
                cursorSway.BeginAnimation(TranslateTransform.XProperty, null);
        }

        private void StopAnimations()
        {
            bridgeSignal.BeginAnimation(Shape.StrokeDashOffsetProperty, null);
            bridgeHub.BeginAnimation(OpacityProperty, null);
            cursorSway.BeginAnimation(TranslateTransform.XProperty, null);
        }

        public void Update(ConnectionVisualState state, bool wireless, bool remote, bool phoneScreenOpen, bool isDark)
        {
            lastState = state;
            var bodyFill = UiTheme.Freeze(isDark ? Color.FromRgb(45, 45, 45) : Color.FromRgb(255, 255, 255));
            var neutralStroke = UiTheme.Freeze(isDark ? Color.FromRgb(78, 78, 78) : Color.FromRgb(204, 210, 219));
            var trackBrush = UiTheme.Freeze(isDark ? Color.FromRgb(64, 64, 64) : Color.FromRgb(222, 226, 232));
            var standFill = UiTheme.Freeze(isDark ? Color.FromRgb(86, 86, 86) : Color.FromRgb(186, 194, 205));
            var screenGrad = FreezeGradient(
                isDark ? Color.FromRgb(29, 41, 57) : Color.FromRgb(36, 52, 76),
                isDark ? Color.FromRgb(36, 52, 77) : Color.FromRgb(45, 68, 98));

            pcBezel.Fill = bodyFill;
            pcBezel.Stroke = neutralStroke;
            pcScreen.Fill = screenGrad;
            pcNeck.Fill = standFill;
            pcStand.Fill = standFill;
            phoneBezel.Fill = bodyFill;
            phoneScreen.Fill = screenGrad;
            bridgeTrack.Stroke = trackBrush;
            bridgeHub.Fill = bodyFill;

            Color accent = state switch
            {
                ConnectionVisualState.Remote => isDark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192),
                ConnectionVisualState.Connected => isDark ? Color.FromRgb(108, 203, 95) : Color.FromRgb(15, 123, 15),
                ConnectionVisualState.Connecting => isDark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192),
                ConnectionVisualState.Warning => isDark ? Color.FromRgb(252, 225, 0) : Color.FromRgb(157, 93, 0),
                ConnectionVisualState.Error => isDark ? Color.FromRgb(255, 153, 164) : Color.FromRgb(196, 43, 28),
                _ => isDark ? Color.FromRgb(130, 130, 130) : Color.FromRgb(148, 154, 164)
            };

            var accentBrush = UiTheme.Freeze(accent);
            bridgeSignal.Stroke = accentBrush;
            bridgeSignal.Opacity = state == ConnectionVisualState.Disconnected ? 0.3 : 1.0;
            bridgeHub.Stroke = state == ConnectionVisualState.Disconnected ? neutralStroke : accentBrush;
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

            cursorArrow.Visibility = state is ConnectionVisualState.Connected or ConnectionVisualState.Remote
                ? Visibility.Visible
                : Visibility.Collapsed;
            cursorArrow.Opacity = remote ? 1.0 : 0.48;

            screenBadge.Fill = UiTheme.Freeze(isDark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192));
            screenGlyph.Foreground = UiTheme.Freeze(isDark ? Color.FromRgb(20, 20, 20) : Color.FromRgb(255, 255, 255));
            var badgeVisibility = phoneScreenOpen ? Visibility.Visible : Visibility.Collapsed;
            screenBadge.Visibility = badgeVisibility;
            screenIconHost.Visibility = badgeVisibility;
            if (IsLoaded) ApplyAnimations(); else StopAnimations();
        }
    }
}
