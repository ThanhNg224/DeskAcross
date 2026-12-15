using System.Windows.Media;
using Microsoft.Win32;

namespace DeskAcross.Windows;

internal enum ConnectionVisualState { Disconnected, Connecting, Warning, Connected, Remote, Error }

internal static class UiTheme
{
    private static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas, Segoe UI");

    public static bool IsDarkMode(string? appearance)
    {
        if (string.Equals(appearance, "dark", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(appearance, "light", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value) return value == 0;
        }
        catch { }
        return false;
    }

    public static ResourceDictionary BuildPalette(bool dark, bool highContrast)
    {
        var dict = new ResourceDictionary();
        if (highContrast)
        {
            dict["DeskPageBg"] = SystemColors.WindowBrush;
            dict["DeskSidebarBg"] = SystemColors.ControlBrush;
            dict["DeskCardBg"] = SystemColors.ControlBrush;
            dict["DeskCardHoverBg"] = SystemColors.HighlightBrush;
            dict["DeskCardBorder"] = SystemColors.WindowFrameBrush;
            dict["DeskDivider"] = SystemColors.WindowFrameBrush;
            dict["DeskStageBg"] = SystemColors.WindowBrush;
            dict["DeskTextPrimary"] = SystemColors.WindowTextBrush;
            dict["DeskTextSecondary"] = SystemColors.WindowTextBrush;
            dict["DeskKeycapBg"] = SystemColors.ControlBrush;
            dict["DeskKeycapBorder"] = SystemColors.WindowFrameBrush;
            dict["DeskNavActiveBg"] = SystemColors.HighlightBrush;
            dict["DeskNavActiveFg"] = SystemColors.HighlightTextBrush;
            dict["DeskBrandAccent"] = SystemColors.HighlightBrush;
            dict["DeskBrandBrush"] = SystemColors.HighlightBrush;
            dict["DeskSuccessBg"] = SystemColors.ControlBrush;
            dict["DeskSuccessFg"] = SystemColors.WindowTextBrush;
            dict["DeskInfoBg"] = SystemColors.ControlBrush;
            dict["DeskInfoFg"] = SystemColors.WindowTextBrush;
            dict["DeskWarnBg"] = SystemColors.ControlBrush;
            dict["DeskWarnFg"] = SystemColors.WindowTextBrush;
            dict["DeskErrorBg"] = SystemColors.ControlBrush;
            dict["DeskErrorFg"] = SystemColors.WindowTextBrush;
            dict["DeskMutedBg"] = SystemColors.ControlBrush;
            dict["DeskMutedFg"] = SystemColors.WindowTextBrush;
            return dict;
        }

        dict["DeskPageBg"] = Freeze(dark ? Color.FromRgb(23, 25, 31) : Color.FromRgb(244, 247, 251));
        dict["DeskSidebarBg"] = Freeze(dark ? Color.FromRgb(18, 20, 26) : Color.FromRgb(236, 241, 248));
        dict["DeskCardBg"] = Freeze(dark ? Color.FromRgb(32, 36, 44) : Color.FromRgb(255, 255, 255));
        dict["DeskCardHoverBg"] = Freeze(dark ? Color.FromRgb(42, 47, 58) : Color.FromRgb(241, 245, 252));
        dict["DeskCardBorder"] = Freeze(dark ? Color.FromRgb(50, 56, 68) : Color.FromRgb(221, 228, 238));
        dict["DeskDivider"] = Freeze(dark ? Color.FromRgb(44, 49, 60) : Color.FromRgb(226, 232, 240));
        dict["DeskStageBg"] = Freeze(dark ? Color.FromRgb(21, 24, 31) : Color.FromRgb(237, 242, 249));
        dict["DeskTextPrimary"] = Freeze(dark ? Color.FromRgb(243, 245, 249) : Color.FromRgb(17, 24, 39));
        dict["DeskTextSecondary"] = Freeze(dark ? Color.FromRgb(156, 163, 175) : Color.FromRgb(91, 101, 119));
        dict["DeskKeycapBg"] = Freeze(dark ? Color.FromRgb(43, 48, 59) : Color.FromRgb(248, 250, 252));
        dict["DeskKeycapBorder"] = Freeze(dark ? Color.FromRgb(70, 78, 95) : Color.FromRgb(203, 213, 225));
        dict["DeskNavActiveBg"] = Freeze(dark ? Color.FromRgb(34, 48, 70) : Color.FromRgb(225, 237, 253));
        dict["DeskNavActiveFg"] = Freeze(dark ? Color.FromRgb(125, 211, 252) : Color.FromRgb(17, 94, 199));
        dict["DeskBrandAccent"] = Freeze(dark ? Color.FromRgb(56, 189, 248) : Color.FromRgb(24, 128, 230));

        var brand = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromRgb(24, 197, 194), 0.0),
                new(Color.FromRgb(29, 130, 230), 0.52),
                new(Color.FromRgb(36, 99, 235), 1.0)
            },
            new Point(0, 0), new Point(1, 1));
        brand.Freeze();
        dict["DeskBrandBrush"] = brand;

        dict["DeskSuccessBg"] = Freeze(dark ? Color.FromRgb(18, 50, 37) : Color.FromRgb(230, 248, 238));
        dict["DeskSuccessFg"] = Freeze(dark ? Color.FromRgb(74, 222, 128) : Color.FromRgb(14, 122, 69));
        dict["DeskInfoBg"] = Freeze(dark ? Color.FromRgb(22, 43, 69) : Color.FromRgb(232, 243, 255));
        dict["DeskInfoFg"] = Freeze(dark ? Color.FromRgb(125, 211, 252) : Color.FromRgb(14, 99, 196));
        dict["DeskWarnBg"] = Freeze(dark ? Color.FromRgb(59, 40, 17) : Color.FromRgb(254, 244, 226));
        dict["DeskWarnFg"] = Freeze(dark ? Color.FromRgb(251, 191, 36) : Color.FromRgb(176, 86, 12));
        dict["DeskErrorBg"] = Freeze(dark ? Color.FromRgb(61, 26, 30) : Color.FromRgb(253, 236, 236));
        dict["DeskErrorFg"] = Freeze(dark ? Color.FromRgb(252, 165, 165) : Color.FromRgb(192, 40, 40));
        dict["DeskMutedBg"] = Freeze(dark ? Color.FromRgb(40, 45, 54) : Color.FromRgb(236, 240, 246));
        dict["DeskMutedFg"] = Freeze(dark ? Color.FromRgb(161, 169, 182) : Color.FromRgb(82, 93, 112));
        return dict;
    }

    public static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public static void ApplyTitleBarTheme(Window window, bool dark)
    {
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            if (hwnd == 0) return;
            int value = dark ? 1 : 0;
            _ = Native.DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int));
        }
        catch { }
    }

    public static TextBlock Glyph(string code, double size = 15, string? brushKey = null)
    {
        var glyph = new TextBlock
        {
            Text = code,
            FontFamily = IconFont,
            FontSize = size,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        if (brushKey is not null) glyph.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        return glyph;
    }

    public static Border Card(UIElement content, Thickness? padding = null, Thickness? margin = null, double radius = 10)
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(radius),
            BorderThickness = new Thickness(1),
            Padding = padding ?? new Thickness(16),
            Margin = margin ?? new Thickness(0, 0, 0, 12),
            Child = content
        };
        card.SetResourceReference(Border.BackgroundProperty, "DeskCardBg");
        card.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        return card;
    }

    public static StackPanel SectionHeader(string glyph, TextBlock titleBlock)
    {
        var iconBox = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(7),
            Margin = new Thickness(0, 0, 10, 0),
            Child = Glyph(glyph, 14, "DeskNavActiveFg")
        };
        iconBox.SetResourceReference(Border.BackgroundProperty, "DeskNavActiveBg");
        titleBlock.FontSize = 15;
        titleBlock.FontWeight = FontWeights.SemiBold;
        titleBlock.VerticalAlignment = VerticalAlignment.Center;
        titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12),
            Children = { iconBox, titleBlock }
        };
    }

    public static Border StatusPill(string glyph, TextBlock textBlock, string bgKey = "DeskMutedBg", string fgKey = "DeskMutedFg")
    {
        var icon = Glyph(glyph, 12, fgKey);
        icon.Margin = new Thickness(0, 0, 6, 0);
        textBlock.FontSize = 12;
        textBlock.FontWeight = FontWeights.SemiBold;
        textBlock.VerticalAlignment = VerticalAlignment.Center;
        textBlock.SetResourceReference(TextBlock.ForegroundProperty, fgKey);
        var pill = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { icon, textBlock }
            }
        };
        pill.SetResourceReference(Border.BackgroundProperty, bgKey);
        return pill;
    }

    public static void UpdatePillColors(Border pill, TextBlock icon, TextBlock label, string bgKey, string fgKey)
    {
        pill.SetResourceReference(Border.BackgroundProperty, bgKey);
        icon.SetResourceReference(TextBlock.ForegroundProperty, fgKey);
        label.SetResourceReference(TextBlock.ForegroundProperty, fgKey);
    }

    public static StackPanel IconButtonContent(string glyph, TextBlock label, double size = 14)
    {
        var icon = Glyph(glyph, size);
        icon.Margin = new Thickness(0, 0, 7, 0);
        label.VerticalAlignment = VerticalAlignment.Center;
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { icon, label }
        };
    }

    public static StackPanel Keycaps(string shortcut)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (shortcut.Contains(" / ", StringComparison.Ordinal))
        {
            var choices = shortcut.Split(" / ", StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < choices.Length; i++)
            {
                if (i > 0) panel.Children.Add(Separator("/"));
                panel.Children.Add(Keycap(choices[i]));
            }
            return panel;
        }
        var parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) panel.Children.Add(Separator("+"));
            panel.Children.Add(Keycap(parts[i]));
        }
        return panel;

        static TextBlock Separator(string symbol)
        {
            var sep = new TextBlock
            {
                Text = symbol,
                FontSize = 11,
                Margin = new Thickness(4, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            sep.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
            return sep;
        }

        static Border Keycap(string text)
        {
            var label = new TextBlock
            {
                Text = text,
                FontFamily = MonoFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
            var cap = new Border
            {
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1, 1, 1, 2),
                Padding = new Thickness(7, 3, 7, 3),
                Child = label
            };
            cap.SetResourceReference(Border.BackgroundProperty, "DeskKeycapBg");
            cap.SetResourceReference(Border.BorderBrushProperty, "DeskKeycapBorder");
            return cap;
        }
    }
}
