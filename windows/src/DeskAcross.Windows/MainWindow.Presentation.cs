using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using DeskAcross.Core;

namespace DeskAcross.Windows;

internal sealed partial class MainWindow
{
    private readonly ComboBox appearance = new() { MinWidth = 148, MinHeight = 32 };
    private readonly Dictionary<TextBox, TextBlock> validation = [];
    private readonly List<ScrollViewer> pageViews = [];
    private readonly List<NavItem> navItems = [];
    private readonly List<TextBlock> navLabels = [];
    private readonly List<Border> navIndicators = [];
    private readonly List<Button> navButtons = [];
    private readonly UiArtwork.ConnectionHeroGraphic heroGraphic = new();
    private readonly TextBlock heroSubtitle = new() { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock heroTransportText = new();
    private Border heroTransportPill = null!;
    private TextBlock heroTransportIcon = null!;
    private readonly Border nextStepBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 12) };
    private readonly TextBlock nextStepIcon = UiTheme.Glyph("\uE946", 15, "DeskInfoFg");
    private readonly Border errorBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
    private readonly Border backgroundWifiBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(16, 12, 16, 0), Visibility = Visibility.Collapsed };
    private readonly Ellipse sidebarStatusDot = new() { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock sidebarStatusText = new() { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel sidebarStatusRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 8, 6, 4) };
    private readonly StackPanel brandTextPanel = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
    private readonly Border navRail = new() { BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(10, 14, 10, 14), MinWidth = 176 };
    private readonly StackPanel footerShortcutHint = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<Edge, Button> stageSlots = [];
    private readonly Dictionary<Edge, TextBlock> stageSlotLabels = [];
    private readonly Border stageMonitorHost = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private Action? refreshEdgeStage;
    private Button connect = null!;
    private string? currentAppearance;
    private bool isDarkTheme;
    private int activePageIndex;

    private sealed record NavItem(string Glyph, string En, string Vi);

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
        return Field("Appearance", "Giao diện", appearance, inline: true);
    }

    private Grid BuildShell()
    {
        var root = new Grid();
        root.SetResourceReference(Grid.BackgroundProperty, "DeskPageBg");
        root.SizeChanged += (_, e) => UpdateResponsiveLayout(e.NewSize.Width);
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // Left navigation rail
        navRail.SetResourceReference(Border.BackgroundProperty, "DeskSidebarBg");
        navRail.SetResourceReference(Border.BorderBrushProperty, "DeskDivider");
        var navStack = new DockPanel { LastChildFill = true };

        var brandRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 2, 4, 16) };
        brandRow.Children.Add(UiArtwork.LoadLogo(30));
        var brandTitle = new TextBlock { Text = "DeskAcross", FontSize = 15, FontWeight = FontWeights.SemiBold };
        brandTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        var brandBadgeText = new TextBlock { FontSize = 10.5, FontWeight = FontWeights.SemiBold };
        Localize("Windows Preview", "Bản thử Windows", v => brandBadgeText.Text = v);
        brandBadgeText.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        brandTextPanel.Children.Add(brandTitle);
        brandTextPanel.Children.Add(brandBadgeText);
        brandRow.Children.Add(brandTextPanel);
        DockPanel.SetDock(brandRow, Dock.Top);
        navStack.Children.Add(brandRow);

        sidebarStatusRow.Children.Add(sidebarStatusDot);
        sidebarStatusRow.Children.Add(sidebarStatusText);
        sidebarStatusText.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        DockPanel.SetDock(sidebarStatusRow, Dock.Bottom);
        navStack.Children.Add(sidebarStatusRow);

        var navList = new StackPanel();
        navStack.Children.Add(navList);
        navRail.Child = navStack;
        navRail.Tag = navList;

        Grid.SetRow(navRail, 0);
        Grid.SetColumn(navRail, 0);
        root.Children.Add(navRail);

        // Main workspace column: banner + pages host (all 4 pages remain in logical tree)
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

        Grid.SetRow(workspace, 0);
        Grid.SetColumn(workspace, 1);
        root.Children.Add(workspace);

        // Sticky footer across bottom
        var footerBar = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(16, 10, 16, 10)
        };
        footerBar.SetResourceReference(Border.BackgroundProperty, "DeskSidebarBg");
        footerBar.SetResourceReference(Border.BorderBrushProperty, "DeskDivider");

        var footerDock = new DockPanel { LastChildFill = true };
        footerShortcutHint.Margin = new Thickness(12, 0, 0, 0);
        var hintLabel = Caption("Release:", "Thoát nhanh:");
        hintLabel.Margin = new Thickness(0, 0, 8, 0);
        hintLabel.VerticalAlignment = VerticalAlignment.Center;
        footerShortcutHint.Children.Add(hintLabel);
        footerShortcutHint.Children.Add(UiTheme.Keycaps("Ctrl+Alt+Shift+Esc"));
        DockPanel.SetDock(footerShortcutHint, Dock.Right);
        footerDock.Children.Add(footerShortcutHint);

        var actions = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var apply = Button("Apply & reconnect", "Áp dụng và kết nối lại", ApplyAsync, glyph: "\uE73E");
        apply.Margin = new Thickness(0, 0, 8, 0);
        apply.SetResourceReference(StyleProperty, "AccentButtonStyle");
        AutomationProperties.SetAutomationId(apply, "ApplySettings");
        actions.Children.Add(apply);

        var release = Button("Return control to PC", "Trả điều khiển về PC", () =>
        {
            model.ReturnLocal();
            return Task.CompletedTask;
        }, glyph: "\uE72B");
        release.Margin = new Thickness(0, 0, 8, 0);
        AutomationProperties.SetAcceleratorKey(release, "Ctrl+Alt+Shift+Esc");
        AutomationProperties.SetAutomationId(release, "ReturnToPC");
        actions.Children.Add(release);

        footerDock.Children.Add(actions);
        footerBar.Child = footerDock;

        Grid.SetRow(footerBar, 1);
        Grid.SetColumn(footerBar, 0);
        Grid.SetColumnSpan(footerBar, 2);
        root.Children.Add(footerBar);

        return root;
    }

    private void SelectPage(int index)
    {
        if (index < 0 || index >= pageViews.Count) return;
        activePageIndex = index;
        for (int i = 0; i < pageViews.Count; i++)
            pageViews[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
        for (int i = 0; i < navButtons.Count; i++)
        {
            bool active = i == index;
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
        UpdateWifiSummary();
    }

    private void UpdateResponsiveLayout(double width)
    {
        bool compact = width < 620;
        navRail.MinWidth = compact ? 54 : 182;
        navRail.Padding = compact ? new Thickness(6, 12, 6, 12) : new Thickness(10, 14, 10, 14);
        brandTextPanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        sidebarStatusRow.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        foreach (var label in navLabels) label.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        footerShortcutHint.Visibility = width < 680 ? Visibility.Collapsed : Visibility.Visible;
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
            ConnectionVisualState.Remote => ("DeskInfoBg", "DeskInfoFg", "\uE8B0", T("Remote active", "Đang điều khiển")),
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

        // Sidebar compact status dot
        sidebarStatusDot.Fill = UiTheme.Freeze(state switch
        {
            ConnectionVisualState.Remote => Color.FromRgb(24, 197, 194),
            ConnectionVisualState.Connected => Color.FromRgb(16, 185, 129),
            ConnectionVisualState.Connecting => Color.FromRgb(56, 189, 248),
            ConnectionVisualState.Warning => Color.FromRgb(245, 158, 11),
            ConnectionVisualState.Error => Color.FromRgb(239, 68, 68),
            _ => Color.FromRgb(148, 163, 184)
        });
        sidebarStatusText.Text = status.Text;

        // Next-step InfoBar tone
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
            hint = T("Turn on DeskAcross and apply the change to connect.", "Bật DeskAcross rồi áp dụng để kết nối.");
        else if (busy)
            hint = T("Checking the connection…", "Đang kiểm tra kết nối…");
        else if (state == "unauthorized" || (model.SelectedSerial is null && model.Devices.Any(d => d.State == "unauthorized") && !model.Devices.Any(d => d.State == "device")))
            hint = T("Unlock your phone. Approve USB debugging only if you recognize this PC.", "Mở khóa điện thoại. Chỉ cho phép gỡ lỗi USB nếu bạn nhận ra PC này.");
        else if (state == "offline")
            hint = T("Phone offline. Reconnect the cable or check that both devices are on the same Wi-Fi.", "Điện thoại ngoại tuyến. Cắm lại cáp hoặc kiểm tra hai máy dùng cùng mạng Wi-Fi.");
        else if (model.SelectedSerial is null && model.Devices.Any(d => d.State == "device"))
            hint = T("Choose a phone below to connect. Discovery updates automatically.", "Chọn điện thoại bên dưới để kết nối. Danh sách tự cập nhật.");
        else if (connect.IsEnabled)
            hint = T("Select Connect to try the selected phone now.", "Chọn Kết nối để thử ngay với điện thoại đã chọn.");
        else if (model.SelectedSerial is not null)
            hint = T("Reconnect your selected phone or choose another one below.", "Kết nối lại điện thoại đã chọn hoặc chọn máy khác bên dưới.");
        else
            hint = T("Enable USB debugging in Developer options. Connect a data cable and unlock the phone. The list refreshes automatically.",
                "Bật Gỡ lỗi USB trong Tùy chọn nhà phát triển. Cắm cáp dữ liệu và mở khóa điện thoại. Danh sách tự cập nhật.");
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
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 4, 0, 12)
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
                Padding = new Thickness(8, 6, 8, 6),
                MinWidth = 64,
                MinHeight = 34,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(1)
            };
            AutomationProperties.SetAutomationId(button, $"EdgeSlot_{side}");
            button.Click += (_, _) => edge.SelectedValue = side;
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
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 10) };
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
                    btn.SetResourceReference(Control.BackgroundProperty, "DeskNavActiveBg");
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
                    btn.SetResourceReference(Control.BackgroundProperty, "DeskCardBg");
                    btn.SetResourceReference(Control.BorderBrushProperty, "DeskCardBorder");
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
        if (generalTab) SelectPage(3);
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
