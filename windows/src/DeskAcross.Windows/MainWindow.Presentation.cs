using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using DeskAcross.Core;

namespace DeskAcross.Windows;

internal sealed partial class MainWindow
{
    private readonly ComboBox appearance = new() { MinWidth = 148, MinHeight = 32 };
    private readonly Dictionary<TextBox, TextBlock> validation = [];
    private readonly List<ScrollViewer> pageViews = [];
    private readonly List<StackPanel> pagePanels = [];
    private readonly List<TextBlock> navLabels = [];
    private readonly List<Border> navIndicators = [];
    private readonly List<Button> navButtons = [];
    private readonly List<UniformGrid> shortcutGrids = [];
    private readonly UiArtwork.ConnectionHeroGraphic heroGraphic = new();
    private readonly TextBlock heroSubtitle = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock heroTransportText = new();
    private Border heroTransportPill = null!;
    private TextBlock heroTransportIcon = null!;
    private readonly Border nextStepBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 14) };
    private readonly TextBlock nextStepIcon = UiTheme.Glyph("\uE946", 15, "DeskInfoFg");
    private readonly Border errorBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 14), Visibility = Visibility.Collapsed };
    private readonly Border backgroundWifiBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(24, 12, 24, 0), Visibility = Visibility.Collapsed };
    private readonly Ellipse sidebarStatusDot = new() { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock sidebarStatusText = new() { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel sidebarStatusRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 8, 8, 2) };
    private readonly TextBlock titleBrandLabel = new() { Text = "DeskAcross", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly Border titleSidebarCell = new() { BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(14, 0, 12, 0) };
    private readonly Border navRail = new() { BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(10, 6, 10, 12), MinWidth = 192 };
    private readonly StackPanel footerShortcutHint = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border savedToast = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, Opacity = 0 };
    private readonly DispatcherTimer savedToastTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly TextBlock maximizeGlyph = UiTheme.Glyph("\uE922", 10.5);
    private Grid shellRoot = null!;
    private readonly Dictionary<Edge, Button> stageSlots = [];
    private readonly Dictionary<Edge, TextBlock> stageSlotLabels = [];
    private readonly Border stageMonitorHost = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private Action? refreshEdgeStage;
    private Button connect = null!;
    private Button? disconnectButton;
    private Expander? adbExpander;
    private string? currentAppearance;
    private bool isDarkTheme;
    private int activePageIndex;

    private static (Border Pill, TextBlock Icon) CreateHeroPill(TextBlock textBlock)
    {
        var icon = UiTheme.Glyph("\uECF0", 12, "DeskMutedFg");
        icon.Margin = new Thickness(0, 0, 6, 0);
        textBlock.FontSize = 12;
        textBlock.FontWeight = FontWeights.SemiBold;
        textBlock.VerticalAlignment = VerticalAlignment.Center;
        textBlock.SetResourceReference(TextBlock.ForegroundProperty, "DeskMutedFg");
        var pill = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, textBlock } }
        };
        pill.SetResourceReference(Border.BackgroundProperty, "DeskMutedBg");
        return (pill, icon);
    }

    // Use WPF's own theme dictionaries at window scope. Leave the input overlay alone.
    // WPF follows Windows contrast themes even for explicit light and dark choices.
    private void ApplyAppearance(string mode)
    {
        bool dark = UiTheme.IsDarkMode(mode);
        if (currentAppearance == mode && isDarkTheme == dark) return;
        var name = mode switch { "light" => "Fluent.Light", "dark" => "Fluent.Dark", _ => "Fluent" };
        var fluent = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/{name}.xaml")
        };
        var palette = UiTheme.BuildPalette(dark, SystemParameters.HighContrast);
        var dictionaries = Resources.MergedDictionaries;
        if (dictionaries.Count == 0)
        {
            dictionaries.Add(fluent);
            dictionaries.Add(palette);
        }
        else
        {
            dictionaries[0] = fluent;
            if (dictionaries.Count > 1) dictionaries[1] = palette;
            else dictionaries.Add(palette);
        }
        currentAppearance = mode;
        isDarkTheme = dark;
        UiTheme.ApplyTitleBarTheme(this, dark);
        refreshEdgeStage?.Invoke();
        if (heroTransportPill is not null) UpdateVisualThemeState();
    }

    private FrameworkElement AppearanceField()
    {
        foreach (var (en, vi) in new[] { ("Use system", "Theo hệ thống"), ("Light", "Sáng"), ("Dark", "Tối") })
        {
            var option = new ComboBoxItem();
            Localize(en, vi, text => option.Content = text);
            appearance.Items.Add(option);
        }
        appearance.SelectionChanged += (_, _) =>
        {
            if (loading) return;
            string preview = appearance.SelectedIndex switch { 1 => "light", 2 => "dark", _ => "system" };
            ApplyAppearance(preview);
        };
        return appearance;
    }

    private Grid BuildShell()
    {
        shellRoot = new Grid();
        shellRoot.SetResourceReference(Grid.BackgroundProperty, "DeskPageBg");
        shellRoot.SizeChanged += (_, e) => UpdateResponsiveLayout(e.NewSize.Width);
        shellRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
        shellRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        shellRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        shellRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        shellRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // Row 0, Col 0: Seamless custom titlebar left header above sidebar
        titleSidebarCell.SetResourceReference(Border.BackgroundProperty, "DeskSidebarBg");
        titleSidebarCell.SetResourceReference(Border.BorderBrushProperty, "DeskDivider");
        var brandHeader = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        brandHeader.Children.Add(UiArtwork.LoadLogo(18));
        titleBrandLabel.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        brandHeader.Children.Add(titleBrandLabel);
        titleSidebarCell.Child = brandHeader;
        Grid.SetRow(titleSidebarCell, 0);
        Grid.SetColumn(titleSidebarCell, 0);
        shellRoot.Children.Add(titleSidebarCell);

        // Row 0, Col 1: Draggable titlebar strip + slim custom caption buttons
        var titleRightBar = new Grid();
        titleRightBar.SetResourceReference(Grid.BackgroundProperty, "DeskPageBg");
        var captionRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var minBtn = new Button { Content = UiTheme.Glyph("\uE921", 10.5) };
        UiTheme.ApplyCaptionButton(minBtn);
        Localize("Minimize", "Thu nhỏ", v => AutomationProperties.SetName(minBtn, v));
        minBtn.Click += (_, _) => WindowState = WindowState.Minimized;

        var maxBtn = new Button { Content = maximizeGlyph };
        UiTheme.ApplyCaptionButton(maxBtn);
        Localize("Maximize", "Phóng to", v => AutomationProperties.SetName(maxBtn, v));
        maxBtn.Click += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        var closeBtn = new Button { Content = UiTheme.Glyph("\uE8BB", 10.5) };
        UiTheme.ApplyCaptionButton(closeBtn, isClose: true);
        Localize("Close", "Đóng", v => AutomationProperties.SetName(closeBtn, v));
        closeBtn.Click += (_, _) => Close();

        captionRow.Children.Add(minBtn);
        captionRow.Children.Add(maxBtn);
        captionRow.Children.Add(closeBtn);
        titleRightBar.Children.Add(captionRow);
        Grid.SetRow(titleRightBar, 0);
        Grid.SetColumn(titleRightBar, 1);
        shellRoot.Children.Add(titleRightBar);

        // Row 1, Col 0: Left navigation rail
        navRail.SetResourceReference(Border.BackgroundProperty, "DeskSidebarBg");
        navRail.SetResourceReference(Border.BorderBrushProperty, "DeskDivider");
        var navStack = new DockPanel { LastChildFill = true };

        sidebarStatusRow.Children.Add(sidebarStatusDot);
        sidebarStatusRow.Children.Add(sidebarStatusText);
        sidebarStatusText.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        DockPanel.SetDock(sidebarStatusRow, Dock.Bottom);
        navStack.Children.Add(sidebarStatusRow);

        var navList = new StackPanel();
        navStack.Children.Add(navList);
        navRail.Child = navStack;
        navRail.Tag = navList;

        Grid.SetRow(navRail, 1);
        Grid.SetColumn(navRail, 0);
        shellRoot.Children.Add(navRail);

        // Row 1, Col 1: Main workspace column
        var workspace = new Grid();
        workspace.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        workspace.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        backgroundWifiBanner.SetResourceReference(Border.BackgroundProperty, "DeskWarnBg");
        backgroundWifiBanner.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        var bgIcon = UiTheme.Glyph("\uE701", 14, "DeskWarnFg");
        bgIcon.Margin = new Thickness(0, 0, 8, 0);
        backgroundWifiStatus.SetResourceReference(TextBlock.ForegroundProperty, "DeskWarnFg");
        backgroundWifiBanner.Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { bgIcon, backgroundWifiStatus }
        };
        Grid.SetRow(backgroundWifiBanner, 0);
        workspace.Children.Add(backgroundWifiBanner);

        Grid.SetRow(pagesHost, 1);
        workspace.Children.Add(pagesHost);

        Grid.SetRow(workspace, 1);
        Grid.SetColumn(workspace, 1);
        shellRoot.Children.Add(workspace);

        // Row 2: Sticky footer bar
        var footerBar = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(16, 10, 16, 10)
        };
        footerBar.SetResourceReference(Border.BackgroundProperty, "DeskSidebarBg");
        footerBar.SetResourceReference(Border.BorderBrushProperty, "DeskDivider");

        var footerDock = new DockPanel { LastChildFill = true };
        footerShortcutHint.Margin = new Thickness(12, 0, 0, 0);
        footerShortcutHint.Children.Add(UiTheme.Keycaps("Ctrl+Alt+Shift+Esc"));
        DockPanel.SetDock(footerShortcutHint, Dock.Right);
        footerDock.Children.Add(footerShortcutHint);

        var actions = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var apply = Button("Save & apply", "Lưu & áp dụng", ApplyAsync, glyph: "\uE73E");
        apply.Margin = new Thickness(0, 0, 8, 0);
        apply.SetResourceReference(StyleProperty, "AccentButtonStyle");
        AutomationProperties.SetAutomationId(apply, "ApplySettings");
        actions.Children.Add(apply);

        var release = Button("Back to PC", "Về lại PC", () =>
        {
            model.ReturnLocal();
            return Task.CompletedTask;
        }, glyph: "\uE72B");
        release.Margin = new Thickness(0, 0, 8, 0);
        AutomationProperties.SetAcceleratorKey(release, "Ctrl+Alt+Shift+Esc");
        AutomationProperties.SetAutomationId(release, "ReturnToPC");
        actions.Children.Add(release);

        savedToast.SetResourceReference(Border.BackgroundProperty, "DeskSuccessBg");
        var savedIcon = UiTheme.Glyph("\uE73E", 12, "DeskSuccessFg");
        savedIcon.Margin = new Thickness(0, 0, 5, 0);
        var savedLabel = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        savedLabel.SetResourceReference(TextBlock.ForegroundProperty, "DeskSuccessFg");
        Localize("Saved", "Đã lưu", v => savedLabel.Text = v);
        savedToast.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { savedIcon, savedLabel } };
        actions.Children.Add(savedToast);
        savedToastTimer.Tick += (_, _) => HideSavedToast();

        footerDock.Children.Add(actions);
        footerBar.Child = footerDock;

        Grid.SetRow(footerBar, 2);
        Grid.SetColumn(footerBar, 0);
        Grid.SetColumnSpan(footerBar, 2);
        shellRoot.Children.Add(footerBar);

        return shellRoot;
    }

    private void ShowSavedToast()
    {
        if (!IsLoaded || SystemParameters.HighContrast) return;
        savedToastTimer.Stop();
        savedToast.Visibility = Visibility.Visible;
        savedToast.BeginAnimation(OpacityProperty, new DoubleAnimation(savedToast.Opacity, 1.0, TimeSpan.FromMilliseconds(180)));
        savedToastTimer.Start();
    }

    private void HideSavedToast()
    {
        savedToastTimer.Stop();
        if (!IsLoaded) { savedToast.Visibility = Visibility.Collapsed; return; }
        var fade = new DoubleAnimation(savedToast.Opacity, 0.0, TimeSpan.FromMilliseconds(240));
        fade.Completed += (_, _) => { if (savedToast.Opacity < 0.05) savedToast.Visibility = Visibility.Collapsed; };
        savedToast.BeginAnimation(OpacityProperty, fade);
    }

    private void UpdateWindowChromeState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        if (shellRoot is not null) shellRoot.Margin = maximized ? new Thickness(7) : new Thickness(0);
        maximizeGlyph.Text = maximized ? "\uE923" : "\uE922";
    }

    private void SelectPage(int index)
    {
        if (index < 0 || index >= pageViews.Count) return;
        bool changed = activePageIndex != index;
        activePageIndex = index;
        for (int i = 0; i < pageViews.Count; i++)
            pageViews[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
        for (int i = 0; i < navButtons.Count; i++)
        {
            bool active = i == index;
            navButtons[i].Tag = active ? "Active" : "Inactive";
            navIndicators[i].Visibility = active ? Visibility.Visible : Visibility.Hidden;
            if (active)
            {
                navButtons[i].SetResourceReference(Control.BackgroundProperty, "DeskNavActiveBg");
                navLabels[i].FontWeight = FontWeights.SemiBold;
                navLabels[i].SetResourceReference(TextBlock.ForegroundProperty, "DeskNavActiveFg");
            }
            else
            {
                navButtons[i].Background = Brushes.Transparent;
                navLabels[i].FontWeight = FontWeights.Normal;
                navLabels[i].SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
            }
        }
        if (changed) UiTheme.AnimatePageEntrance(pagePanels[index]);
        UpdateWifiSummary();
    }

    private void UpdateResponsiveLayout(double width)
    {
        bool compact = width < 620;
        navRail.MinWidth = compact ? 54 : 192;
        navRail.Padding = compact ? new Thickness(6, 6, 6, 10) : new Thickness(10, 6, 10, 12);
        titleSidebarCell.Padding = compact ? new Thickness(18, 0, 18, 0) : new Thickness(14, 0, 12, 0);
        titleBrandLabel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        sidebarStatusRow.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        foreach (var label in navLabels) label.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        footerShortcutHint.Visibility = width < 680 ? Visibility.Collapsed : Visibility.Visible;
        int cols = width < 580 ? 1 : 2;
        foreach (var grid in shortcutGrids) grid.Columns = cols;
    }

    private static void Announce(TextBlock label, string value)
    {
        if (label.Text == value) return;
        label.Text = value;
        if (value.Length == 0 || !label.IsVisible || !AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(label)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void UpdateVisualThemeState()
    {
        bool wireless = model.SelectedSerial is { } selected && AdbClient.IsWirelessSerial(selected);
        ConnectionVisualState state = !string.IsNullOrEmpty(model.Error) || model.Status == "Error"
            ? ConnectionVisualState.Error
            : model.Remote
                ? ConnectionVisualState.Remote
                : model.Connected
                    ? ConnectionVisualState.Connected
                    : model.Status is "Connecting" or "Reconnecting" or "Restarting ADB" or "Starting"
                        ? ConnectionVisualState.Connecting
                        : model.DetectedDifferentDevice || !model.Settings.Enabled ||
                          model.Devices.Any(d => d.Serial == model.SelectedSerial && d.State is "unauthorized" or "offline")
                            ? ConnectionVisualState.Warning
                            : ConnectionVisualState.Disconnected;

        heroGraphic.Update(state, wireless, model.Remote, model.PhoneScreenOpen, isDarkTheme);

        var (pillBg, pillFg, pillGlyph, pillLabel) = state switch
        {
            ConnectionVisualState.Remote => ("DeskInfoBg", "DeskInfoFg", "\uE8B0", T("Active", "Đang điều khiển")),
            ConnectionVisualState.Connected => ("DeskSuccessBg", "DeskSuccessFg", wireless ? "\uE701" : "\uECF0", wireless ? "Wi-Fi" : "USB"),
            ConnectionVisualState.Connecting => ("DeskInfoBg", "DeskInfoFg", "\uE895", T("Connecting", "Đang kết nối")),
            ConnectionVisualState.Warning => ("DeskWarnBg", "DeskWarnFg", "\uE7BA", T("Attention", "Cần kiểm tra")),
            ConnectionVisualState.Error => ("DeskErrorBg", "DeskErrorFg", "\uEA39", T("Error", "Lỗi")),
            _ => ("DeskMutedBg", "DeskMutedFg", wireless ? "\uE701" : "\uECF0", T("Standby", "Chờ kết nối"))
        };
        heroTransportPill.SetResourceReference(Border.BackgroundProperty, pillBg);
        heroTransportIcon.SetResourceReference(TextBlock.ForegroundProperty, pillFg);
        heroTransportIcon.Text = pillGlyph;
        heroTransportText.SetResourceReference(TextBlock.ForegroundProperty, pillFg);
        heroTransportText.Text = pillLabel;

        sidebarStatusDot.Fill = UiTheme.Freeze(state switch
        {
            ConnectionVisualState.Remote => isDarkTheme ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192),
            ConnectionVisualState.Connected => isDarkTheme ? Color.FromRgb(108, 203, 95) : Color.FromRgb(15, 123, 15),
            ConnectionVisualState.Connecting => isDarkTheme ? Color.FromRgb(96, 205, 255) : Color.FromRgb(0, 103, 192),
            ConnectionVisualState.Warning => isDarkTheme ? Color.FromRgb(252, 225, 0) : Color.FromRgb(157, 93, 0),
            ConnectionVisualState.Error => isDarkTheme ? Color.FromRgb(255, 153, 164) : Color.FromRgb(196, 43, 28),
            _ => Color.FromRgb(140, 140, 140)
        });
        UiTheme.PulseDot(sidebarStatusDot, state is ConnectionVisualState.Connected or ConnectionVisualState.Remote);
        sidebarStatusText.Text = status.Text;

        bool warnHint = state is ConnectionVisualState.Warning or ConnectionVisualState.Error;
        nextStepBanner.SetResourceReference(Border.BackgroundProperty, warnHint ? "DeskWarnBg" : "DeskInfoBg");
        nextStepBanner.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        nextStepIcon.SetResourceReference(TextBlock.ForegroundProperty, warnHint ? "DeskWarnFg" : "DeskInfoFg");
        nextStepIcon.Text = warnHint ? "\uE7BA" : "\uE946";
    }

    private void UpdateConnectionActions()
    {
        bool wireless = model.SelectedSerial is { } selected && AdbClient.IsWirelessSerial(selected);
        string? state = model.Devices.FirstOrDefault(d => d.Serial == model.SelectedSerial)?.State;
        bool busy = model.Status is "Connecting" or "Reconnecting" or "Restarting ADB" or "Starting";
        connect.IsEnabled = model.Settings.Enabled && !busy && !model.Connected && !model.DetectedDifferentDevice
            && !missingAdb && (state == "device" || (state is null && wireless));
        if (disconnectButton is not null)
            disconnectButton.Visibility = model.Connected || busy ? Visibility.Visible : Visibility.Collapsed;
        string hint;
        if (model.DetectedDifferentDevice)
            hint = T("This is a different phone. Check its identity before switching.", "Đây là điện thoại khác. Hãy kiểm tra đúng thiết bị trước khi chuyển.");
        else if (model.PhoneScreenOpen)
            hint = T("Close the phone window to resume screen-edge control.", "Đóng cửa sổ điện thoại để tiếp tục điều khiển qua cạnh màn hình.");
        else if (model.Connected)
            hint = model.Remote
                ? T("Press Ctrl+Alt+Shift+Esc to return to this PC.", "Nhấn Ctrl+Alt+Shift+Esc để trở lại PC.")
                : EdgeHint(model.Settings.Edge);
        else if (missingAdb)
            hint = T("Android tools are missing. Open settings to choose or install them.", "Thiếu công cụ Android. Mở cài đặt để chọn hoặc cài công cụ.");
        else if (!model.Settings.Enabled)
            hint = T("Turn on DeskAcross and save to connect.", "Bật DeskAcross rồi lưu để kết nối.");
        else if (busy)
            hint = T("Checking the connection…", "Đang kiểm tra kết nối…");
        else if (state == "unauthorized" || (model.SelectedSerial is null && model.Devices.Any(d => d.State == "unauthorized") && !model.Devices.Any(d => d.State == "device")))
            hint = T("Unlock your phone. Approve USB debugging only if you recognize this PC.", "Mở khóa điện thoại. Chỉ cho phép gỡ lỗi USB nếu bạn nhận ra PC này.");
        else if (state == "offline")
            hint = T("Phone offline. Reconnect the cable or check that both devices are on the same Wi-Fi.", "Điện thoại ngoại tuyến. Cắm lại cáp hoặc kiểm tra hai máy dùng cùng mạng Wi-Fi.");
        else if (model.SelectedSerial is null && model.Devices.Any(d => d.State == "device"))
            hint = T("Choose a phone below to connect.", "Chọn điện thoại bên dưới để kết nối.");
        else if (connect.IsEnabled)
            hint = T("Press Connect to start controlling your phone.", "Nhấn Kết nối để bắt đầu điều khiển điện thoại.");
        else if (model.SelectedSerial is not null)
            hint = T("Plug in your phone or select another one below.", "Cắm lại điện thoại hoặc chọn máy khác bên dưới.");
        else
            hint = T("Turn on USB debugging, plug in your phone and tap Allow.",
                "Bật Gỡ lỗi USB, cắm cáp điện thoại và bấm Cho phép.");
        nextStep.Text = hint;
        AutomationProperties.SetHelpText(device, hint);
        UpdateVisualThemeState();
    }

    private string EdgeHint(Edge side) => side switch
    {
        Edge.Left => T("Move past the left edge to control Android.", "Di chuột qua cạnh trái để điều khiển Android."),
        Edge.Top => T("Move past the top edge to control Android.", "Di chuột qua cạnh trên để điều khiển Android."),
        Edge.Bottom => T("Move past the bottom edge to control Android.", "Di chuột qua cạnh dưới để điều khiển Android."),
        _ => T("Move past the right edge to control Android.", "Di chuột qua cạnh phải để điều khiển Android.")
    };

    // Keep the native, keyboard-operable picker while allowing direct click selection on the stage diagram.
    private FrameworkElement EdgePreview()
    {
        var panel = new StackPanel();
        var stage = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14),
            Margin = new Thickness(16, 14, 16, 10)
        };
        stage.SetResourceReference(Border.BackgroundProperty, "DeskStageBg");
        stage.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");

        var map = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
        for (int i = 0; i < 3; i++)
        {
            map.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            map.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        Grid.SetColumn(stageMonitorHost, 1);
        Grid.SetRow(stageMonitorHost, 1);
        stageMonitorHost.Margin = new Thickness(6);
        map.Children.Add(stageMonitorHost);

        void AddSlot(Edge side, int col, int row)
        {
            var button = new Button
            {
                Margin = new Thickness(4),
                Padding = new Thickness(10, 6, 10, 6),
                MinWidth = 68,
                MinHeight = 32,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(1)
            };
            UiTheme.ApplyStageSlot(button);
            AutomationProperties.SetAutomationId(button, $"EdgeSlot_{side}");
            button.Click += (_, _) =>
            {
                edge.SelectedValue = side;
                UiTheme.AnimateSubtlePop(button);
            };
            var label = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.Medium };
            stageSlotLabels[side] = label;
            stageSlots[side] = button;
            Grid.SetColumn(button, col);
            Grid.SetRow(button, row);
            map.Children.Add(button);
        }

        AddSlot(Edge.Top, 1, 0);
        AddSlot(Edge.Left, 0, 1);
        AddSlot(Edge.Right, 2, 1);
        AddSlot(Edge.Bottom, 1, 2);

        stage.Child = map;
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(16, 0, 16, 12) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");

        void Update()
        {
            var active = edge.SelectedValue is Edge side ? side : Edge.Right;
            stageMonitorHost.Child = UiArtwork.CreateStageMonitor(active, isDarkTheme);
            foreach (var slot in stageSlots)
            {
                var slotSide = slot.Key;
                var btn = slot.Value;
                bool selected = slotSide == active;
                string title = slotSide switch
                {
                    Edge.Left => T("Left", "Trái"),
                    Edge.Right => T("Right", "Phải"),
                    Edge.Top => T("Top", "Trên"),
                    _ => T("Bottom", "Dưới")
                };
                AutomationProperties.SetName(btn, title);
                if (selected)
                {
                    btn.SetResourceReference(Control.BackgroundProperty, "DeskAccentSubtleBg");
                    btn.SetResourceReference(Control.BorderBrushProperty, "DeskBrandAccent");
                    var holder = new StackPanel
                    {
                        Orientation = slotSide is Edge.Left or Edge.Right ? Orientation.Horizontal : Orientation.Vertical,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    var phoneArt = UiArtwork.CreateStagePhone(isDarkTheme);
                    var arrow = UiArtwork.CreateCrossingArrow(slotSide);
                    if (slotSide is Edge.Left or Edge.Top)
                    {
                        holder.Children.Add(phoneArt);
                        holder.Children.Add(arrow);
                    }
                    else
                    {
                        holder.Children.Add(arrow);
                        holder.Children.Add(phoneArt);
                    }
                    btn.Content = holder;
                }
                else
                {
                    btn.Background = Brushes.Transparent;
                    btn.SetResourceReference(Control.BorderBrushProperty, "DeskDivider");
                    var lbl = stageSlotLabels[slotSide];
                    lbl.Text = title;
                    lbl.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
                    btn.Content = lbl;
                }
            }
            hint.Text = EdgeHint(active);
            AutomationProperties.SetHelpText(edge, hint.Text);
        }

        refreshEdgeStage = Update;
        edge.SelectionChanged += (_, _) => Update();
        translate.Add(Update);
        panel.Children.Add(stage);
        panel.Children.Add(hint);
        return panel;
    }

    private void ClearValidation(TextBox field)
    {
        validation[field].Visibility = Visibility.Collapsed;
        validation[field].Text = "";
        field.ClearValue(AutomationProperties.HelpTextProperty);
    }

    private void Invalid(TextBox field, string message, bool generalTab = false)
    {
        if (generalTab)
        {
            SelectPage(3);
            if (adbExpander is not null) adbExpander.IsExpanded = true;
        }
        else if (field == pointer || field == scroll) SelectPage(1);
        var note = validation[field];
        note.Visibility = Visibility.Visible;
        Announce(note, message);
        AutomationProperties.SetHelpText(field, message);
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            field.Focus();
            field.SelectAll();
            note.BringIntoView();
        }));
    }

    private bool ReadSpeed(TextBox field, out double value)
    {
        if (TrySpeed(field.Text, out value)) return true;
        Invalid(field, T("Enter a speed from 0.1 to 10.", "Nhập tốc độ từ 0,1 đến 10."));
        return false;
    }

    internal static bool TrySpeed(string text, out double value) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value) && value is >= 0.1 and <= 10;
}
