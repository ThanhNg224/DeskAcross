using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using Microsoft.Win32;

namespace DeskAcross.Windows;

internal enum ConnectionVisualState { Disconnected, Connecting, Warning, Connected, Remote, Error }

internal static class UiTheme
{
    private static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas, Segoe UI");
    private static readonly Lazy<ControlTemplate> ToggleTemplate = new(BuildToggleSwitchTemplate);
    private static readonly Lazy<ControlTemplate> NavButtonTemplate = new(BuildNavButtonTemplate);
    private static readonly Lazy<ControlTemplate> SegmentedRadioTemplate = new(BuildSegmentedRadioTemplate);
    private static readonly Lazy<ControlTemplate> StageSlotTemplate = new(BuildStageSlotTemplate);
    private static readonly Lazy<ControlTemplate> CaptionButtonTemplate = new(() => BuildCaptionButtonTemplate(isClose: false));
    private static readonly Lazy<ControlTemplate> CloseCaptionButtonTemplate = new(() => BuildCaptionButtonTemplate(isClose: true));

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
            dict["DeskTrackBg"] = SystemColors.ControlBrush;
            dict["DeskTextPrimary"] = SystemColors.WindowTextBrush;
            dict["DeskTextSecondary"] = SystemColors.WindowTextBrush;
            dict["DeskKeycapBg"] = SystemColors.ControlBrush;
            dict["DeskKeycapBorder"] = SystemColors.WindowFrameBrush;
            dict["DeskNavActiveBg"] = SystemColors.HighlightBrush;
            dict["DeskNavHoverBg"] = SystemColors.HighlightBrush;
            dict["DeskNavActiveFg"] = SystemColors.HighlightTextBrush;
            dict["DeskBrandAccent"] = SystemColors.HighlightBrush;
            dict["DeskBrandBrush"] = SystemColors.HighlightBrush;
            dict["DeskAccentSubtleBg"] = SystemColors.ControlBrush;
            dict["DeskToggleThumbChecked"] = SystemColors.HighlightTextBrush;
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

        // Authentic Windows 11 WinUI 3 neutral layered surfaces
        dict["DeskSidebarBg"] = Freeze(dark ? Color.FromRgb(28, 28, 28) : Color.FromRgb(243, 243, 243));
        dict["DeskPageBg"] = Freeze(dark ? Color.FromRgb(32, 32, 32) : Color.FromRgb(249, 249, 249));
        dict["DeskCardBg"] = Freeze(dark ? Color.FromRgb(43, 43, 43) : Color.FromRgb(255, 255, 255));
        dict["DeskCardHoverBg"] = Freeze(dark ? Color.FromRgb(50, 50, 50) : Color.FromRgb(245, 245, 245));
        dict["DeskCardBorder"] = Freeze(dark ? Color.FromRgb(56, 56, 56) : Color.FromRgb(229, 229, 229));
        dict["DeskDivider"] = Freeze(dark ? Color.FromRgb(52, 52, 52) : Color.FromRgb(234, 234, 234));
        dict["DeskStageBg"] = Freeze(dark ? Color.FromRgb(27, 27, 27) : Color.FromRgb(243, 243, 243));
        dict["DeskTrackBg"] = Freeze(dark ? Color.FromRgb(36, 36, 36) : Color.FromRgb(237, 237, 237));
        dict["DeskTextPrimary"] = Freeze(dark ? Color.FromRgb(255, 255, 255) : Color.FromRgb(26, 26, 26));
        dict["DeskTextSecondary"] = Freeze(dark ? Color.FromRgb(166, 166, 166) : Color.FromRgb(94, 94, 94));
        dict["DeskKeycapBg"] = Freeze(dark ? Color.FromRgb(51, 51, 51) : Color.FromRgb(250, 250, 250));
        dict["DeskKeycapBorder"] = Freeze(dark ? Color.FromRgb(74, 74, 74) : Color.FromRgb(212, 212, 212));
        dict["DeskNavActiveBg"] = Freeze(dark ? Color.FromRgb(45, 45, 45) : Color.FromRgb(234, 234, 234));
        dict["DeskNavHoverBg"] = Freeze(dark ? Color.FromRgb(39, 39, 39) : Color.FromRgb(236, 236, 236));
        dict["DeskNavActiveFg"] = Freeze(dark ? Color.FromRgb(255, 255, 255) : Color.FromRgb(26, 26, 26));
        dict["DeskBrandAccent"] = Freeze(dark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192));
        dict["DeskBrandBrush"] = dict["DeskBrandAccent"];
        dict["DeskAccentSubtleBg"] = Freeze(dark ? Color.FromRgb(30, 50, 70) : Color.FromRgb(235, 243, 252));
        dict["DeskToggleThumbChecked"] = Freeze(dark ? Color.FromRgb(20, 20, 20) : Color.FromRgb(255, 255, 255));

        dict["DeskSuccessBg"] = Freeze(dark ? Color.FromRgb(27, 46, 35) : Color.FromRgb(234, 246, 238));
        dict["DeskSuccessFg"] = Freeze(dark ? Color.FromRgb(108, 203, 95) : Color.FromRgb(15, 123, 15));
        dict["DeskInfoBg"] = Freeze(dark ? Color.FromRgb(32, 43, 56) : Color.FromRgb(239, 246, 253));
        dict["DeskInfoFg"] = Freeze(dark ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192));
        dict["DeskWarnBg"] = Freeze(dark ? Color.FromRgb(56, 44, 24) : Color.FromRgb(255, 244, 229));
        dict["DeskWarnFg"] = Freeze(dark ? Color.FromRgb(252, 225, 0) : Color.FromRgb(157, 93, 0));
        dict["DeskErrorBg"] = Freeze(dark ? Color.FromRgb(60, 31, 33) : Color.FromRgb(253, 231, 233));
        dict["DeskErrorFg"] = Freeze(dark ? Color.FromRgb(255, 153, 164) : Color.FromRgb(196, 43, 28));
        dict["DeskMutedBg"] = Freeze(dark ? Color.FromRgb(48, 48, 48) : Color.FromRgb(238, 238, 238));
        dict["DeskMutedFg"] = Freeze(dark ? Color.FromRgb(176, 176, 176) : Color.FromRgb(96, 96, 96));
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
            int darkMode = dark ? 1 : 0;
            _ = Native.DwmSetWindowAttribute(hwnd, 20, ref darkMode, sizeof(int));
            int roundCorners = 2; // DWMWCP_ROUND
            _ = Native.DwmSetWindowAttribute(hwnd, 33, ref roundCorners, sizeof(int));
            // COLORREF is 0x00BBGGRR; DWMWA_COLOR_DEFAULT (0xFFFFFFFF) lets Windows handle High Contrast.
            int borderColor = SystemParameters.HighContrast
                ? unchecked((int)0xFFFFFFFF)
                : (dark ? 0x003D3D3D : 0x00D8D8D8);
            _ = Native.DwmSetWindowAttribute(hwnd, 34, ref borderColor, sizeof(int));
        }
        catch { }
    }

    public static void ApplyToggleSwitch(CheckBox toggle)
    {
        toggle.Template = ToggleTemplate.Value;
        toggle.VerticalAlignment = VerticalAlignment.Center;
        toggle.Cursor = System.Windows.Input.Cursors.Hand;
    }

    public static void ApplyNavButton(Button button)
    {
        button.Template = NavButtonTemplate.Value;
        button.Cursor = System.Windows.Input.Cursors.Hand;
    }

    public static void ApplySegmentedRadio(RadioButton radio)
    {
        radio.Template = SegmentedRadioTemplate.Value;
        radio.Cursor = System.Windows.Input.Cursors.Hand;
    }

    public static void ApplyStageSlot(Button button)
    {
        button.Template = StageSlotTemplate.Value;
        button.Cursor = System.Windows.Input.Cursors.Hand;
    }

    public static void ApplyCaptionButton(Button button, bool isClose = false)
    {
        button.Template = isClose ? CloseCaptionButtonTemplate.Value : CaptionButtonTemplate.Value;
        button.Width = 44;
        button.Height = 36;
        button.Margin = new Thickness(0);
        button.Padding = new Thickness(0);
        button.BorderThickness = new Thickness(0);
        button.Background = Brushes.Transparent;
        button.Focusable = false;
        WindowChrome.SetIsHitTestVisibleInChrome(button, true);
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

    public static TextBlock PageTitle(TextBlock titleBlock)
    {
        titleBlock.FontSize = 24;
        titleBlock.FontWeight = FontWeights.SemiBold;
        titleBlock.Margin = new Thickness(0, 0, 0, 16);
        titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        return titleBlock;
    }

    public static TextBlock SectionTitle(TextBlock titleBlock)
    {
        titleBlock.FontSize = 13.5;
        titleBlock.FontWeight = FontWeights.SemiBold;
        titleBlock.Margin = new Thickness(2, 14, 0, 8);
        titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        return titleBlock;
    }

    public static Border Card(UIElement content, Thickness? padding = null, Thickness? margin = null, double radius = 8)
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

    public static Border SettingsCard(params UIElement[] rows)
    {
        var stack = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            if (i > 0) stack.Children.Add(SettingsDivider());
            stack.Children.Add(rows[i]);
        }
        return Card(stack, padding: new Thickness(0), margin: new Thickness(0, 0, 0, 10), radius: 8);
    }

    public static Border SettingsDivider(Thickness? margin = null)
    {
        var line = new Border { Height = 1, Margin = margin ?? new Thickness(0) };
        line.SetResourceReference(Border.BackgroundProperty, "DeskDivider");
        return line;
    }

    public static Grid SettingsRow(string? glyph, UIElement leftContent, UIElement? rightControl = null, Thickness? padding = null)
    {
        var grid = new Grid { Margin = padding ?? new Thickness(16, 12, 16, 12), MinHeight = 32 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        if (glyph is not null)
        {
            var icon = Glyph(glyph, 16, "DeskTextSecondary");
            icon.Width = 20;
            icon.Margin = new Thickness(0, 0, 14, 0);
            icon.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(icon, 0);
            grid.Children.Add(icon);
        }

        if (leftContent is FrameworkElement fe)
        {
            fe.VerticalAlignment = VerticalAlignment.Center;
            fe.Margin = new Thickness(0, 0, rightControl is null ? 0 : 16, 0);
        }
        Grid.SetColumn(leftContent, 1);
        grid.Children.Add(leftContent);

        if (rightControl is not null)
        {
            if (rightControl is FrameworkElement rightFe) rightFe.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rightControl, 2);
            grid.Children.Add(rightControl);
        }
        return grid;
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
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1, 1, 1, 2),
                Padding = new Thickness(7, 3, 7, 3),
                Child = label
            };
            cap.SetResourceReference(Border.BackgroundProperty, "DeskKeycapBg");
            cap.SetResourceReference(Border.BorderBrushProperty, "DeskKeycapBorder");
            return cap;
        }
    }

    public static void AnimatePageEntrance(UIElement panel)
    {
        if (SystemParameters.HighContrast) return;
        if (panel is FrameworkElement fe && !fe.IsLoaded) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var transform = panel.RenderTransform as TranslateTransform ?? new TranslateTransform();
        panel.RenderTransform = transform;
        panel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
        transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6.0, 0.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
    }

    public static void AnimateSubtlePop(UIElement element)
    {
        if (SystemParameters.HighContrast) return;
        if (element is FrameworkElement fe && !fe.IsLoaded) return;
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = element.RenderTransform as ScaleTransform ?? new ScaleTransform(1, 1);
        element.RenderTransform = scale;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.6, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.94, 1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
    }

    public static void PulseDot(UIElement dot, bool active)
    {
        if (!active || SystemParameters.HighContrast || (dot is FrameworkElement fe && !fe.IsLoaded))
        {
            dot.BeginAnimation(UIElement.OpacityProperty, null);
            dot.Opacity = 1.0;
            return;
        }
        dot.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, 0.35, TimeSpan.FromMilliseconds(1400))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
    }

    private static ControlTemplate BuildToggleSwitchTemplate()
    {
        const string xaml = """
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="CheckBox">
              <Border x:Name="Track" Width="40" Height="20" CornerRadius="10" BorderThickness="1"
                      Background="Transparent" BorderBrush="{DynamicResource DeskTextSecondary}" SnapsToDevicePixels="True">
                <Ellipse x:Name="Thumb" Width="12" Height="12" HorizontalAlignment="Left" VerticalAlignment="Center"
                         Margin="3,0,0,0" Fill="{DynamicResource DeskTextSecondary}">
                  <Ellipse.RenderTransform>
                    <TranslateTransform x:Name="ThumbOffset" X="0" />
                  </Ellipse.RenderTransform>
                </Ellipse>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsChecked" Value="True">
                  <Setter TargetName="Track" Property="Background" Value="{DynamicResource DeskBrandAccent}" />
                  <Setter TargetName="Track" Property="BorderBrush" Value="{DynamicResource DeskBrandAccent}" />
                  <Setter TargetName="Thumb" Property="Fill" Value="{DynamicResource DeskToggleThumbChecked}" />
                  <Trigger.EnterActions>
                    <BeginStoryboard>
                      <Storyboard>
                        <DoubleAnimation Storyboard.TargetName="ThumbOffset" Storyboard.TargetProperty="X"
                                         To="20" Duration="0:0:0.14">
                          <DoubleAnimation.EasingFunction>
                            <CubicEase EasingMode="EaseOut" />
                          </DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                      </Storyboard>
                    </BeginStoryboard>
                  </Trigger.EnterActions>
                  <Trigger.ExitActions>
                    <BeginStoryboard>
                      <Storyboard>
                        <DoubleAnimation Storyboard.TargetName="ThumbOffset" Storyboard.TargetProperty="X"
                                         To="0" Duration="0:0:0.14">
                          <DoubleAnimation.EasingFunction>
                            <CubicEase EasingMode="EaseOut" />
                          </DoubleAnimation.EasingFunction>
                        </DoubleAnimation>
                      </Storyboard>
                    </BeginStoryboard>
                  </Trigger.ExitActions>
                </Trigger>
                <MultiTrigger>
                  <MultiTrigger.Conditions>
                    <Condition Property="IsChecked" Value="False" />
                    <Condition Property="IsMouseOver" Value="True" />
                  </MultiTrigger.Conditions>
                  <Setter TargetName="Track" Property="Background" Value="{DynamicResource DeskCardHoverBg}" />
                </MultiTrigger>
                <MultiTrigger>
                  <MultiTrigger.Conditions>
                    <Condition Property="IsChecked" Value="True" />
                    <Condition Property="IsMouseOver" Value="True" />
                  </MultiTrigger.Conditions>
                  <Setter TargetName="Track" Property="Opacity" Value="0.88" />
                </MultiTrigger>
                <Trigger Property="IsEnabled" Value="False">
                  <Setter Property="Opacity" Value="0.45" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    private static ControlTemplate BuildNavButtonTemplate()
    {
        const string xaml = """
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="Button">
              <Border x:Name="Chrome" CornerRadius="6" Background="{TemplateBinding Background}"
                      Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">
                <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                                  VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
              </Border>
              <ControlTemplate.Triggers>
                <MultiTrigger>
                  <MultiTrigger.Conditions>
                    <Condition Property="IsMouseOver" Value="True" />
                    <Condition Property="Tag" Value="Inactive" />
                  </MultiTrigger.Conditions>
                  <Setter TargetName="Chrome" Property="Background" Value="{DynamicResource DeskNavHoverBg}" />
                </MultiTrigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    private static ControlTemplate BuildSegmentedRadioTemplate()
    {
        const string xaml = """
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="RadioButton">
              <Border x:Name="Segment" CornerRadius="5" Padding="14,6" Background="Transparent"
                      BorderThickness="1" BorderBrush="Transparent" SnapsToDevicePixels="True">
                <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsChecked" Value="True">
                  <Setter TargetName="Segment" Property="Background" Value="{DynamicResource DeskCardBg}" />
                  <Setter TargetName="Segment" Property="BorderBrush" Value="{DynamicResource DeskCardBorder}" />
                </Trigger>
                <MultiTrigger>
                  <MultiTrigger.Conditions>
                    <Condition Property="IsChecked" Value="False" />
                    <Condition Property="IsMouseOver" Value="True" />
                  </MultiTrigger.Conditions>
                  <Setter TargetName="Segment" Property="Background" Value="{DynamicResource DeskNavHoverBg}" />
                </MultiTrigger>
                <Trigger Property="IsEnabled" Value="False">
                  <Setter Property="Opacity" Value="0.48" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    private static ControlTemplate BuildStageSlotTemplate()
    {
        const string xaml = """
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="Button">
              <Border x:Name="Slot" CornerRadius="8" Background="{TemplateBinding Background}"
                      BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}"
                      Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">
                <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                  <Setter TargetName="Slot" Property="Background" Value="{DynamicResource DeskNavHoverBg}" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    private static ControlTemplate BuildCaptionButtonTemplate(bool isClose)
    {
        string hoverBg = isClose ? "#C42B1C" : "{DynamicResource DeskNavHoverBg}";
        string hoverFg = isClose ? "#FFFFFF" : "{DynamicResource DeskTextPrimary}";
        string xaml = $$"""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="Button">
              <Border x:Name="Chrome" Background="Transparent" SnapsToDevicePixels="True">
                <ContentPresenter x:Name="GlyphHost" HorizontalAlignment="Center" VerticalAlignment="Center"
                                  TextElement.Foreground="{DynamicResource DeskTextSecondary}" />
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                  <Setter TargetName="Chrome" Property="Background" Value="{{hoverBg}}" />
                  <Setter TargetName="GlyphHost" Property="TextElement.Foreground" Value="{{hoverFg}}" />
                </Trigger>
                <Trigger Property="IsPressed" Value="True">
                  <Setter TargetName="Chrome" Property="Opacity" Value="0.82" />
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """;
        return (ControlTemplate)XamlReader.Parse(xaml);
    }
}
