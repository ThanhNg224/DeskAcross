using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DeskAcross.Core;

namespace DeskAcross.Windows;

internal sealed partial class MainWindow : Window
{
    private readonly AppModel model;
    private readonly Grid pagesHost = new();
    private readonly TextBlock status = new() { FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock error = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ScrollViewer errorDetails;
    private readonly TextBlock autoWifiStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Border autoWifiBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 6, 0, 4), Visibility = Visibility.Collapsed };
    private readonly CheckBox autoWifi = new();
    private readonly StackPanel transportPanel = new() { Margin = new Thickness(0, 10, 0, 4) };
    private readonly TextBlock transportLabel = new() { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
    private readonly RadioButton usbTransport = new() { GroupName = "PhoneTransport", Margin = new Thickness(0, 0, 16, 0) };
    private readonly RadioButton wifiTransport = new() { GroupName = "PhoneTransport" };
    private Button? useDetectedDevice;
    private Button? disconnectWifiButton;
    private Button? retryAutoWifiButton, restartAdbButton, resumeAutoWifiButton;
    private readonly ComboBox device = new() { DisplayMemberPath = "Label", SelectedValuePath = "Serial", MinHeight = 34 };
    private readonly TextBox adb = new(), pointer = new(), scroll = new(), host = new(), port = new() { Text = "5555" };
    private readonly Slider pointerSlider = new() { Minimum = 0.1, Maximum = 10, TickFrequency = 0.1, IsSnapToTickEnabled = true, SmallChange = 0.1, LargeChange = 0.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly Slider scrollSlider = new() { Minimum = 0.1, Maximum = 10, TickFrequency = 0.1, IsSnapToTickEnabled = true, SmallChange = 0.1, LargeChange = 0.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox edge = new() { MinHeight = 34 };
    private readonly ComboBox language = new() { ItemsSource = new[] { "English", "Tiếng Việt" }, MinHeight = 34 };
    private readonly CheckBox enabled = new(), back = new(), invert = new(), clipboard = new(), composed = new(), startup = new();
    private readonly StackPanel setupTools = new();
    private readonly TextBlock nextStep = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock backgroundWifiStatus = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock adbPillText = new();
    private readonly TextBlock adbPillIcon = UiTheme.Glyph("\uE73E", 12, "DeskSuccessFg");
    private Border adbStatusPill = null!;
    private readonly List<Action> translate = [];
    private bool missingAdb;
    private bool loading;
    private bool syncingSpeed;
    private string devicesKey = "";
    private sealed record DeviceChoice(string Serial, string Label);
    private string T(string en, string vi) => model.Settings.Language == "vi" ? vi : en;

    public MainWindow(AppModel model)
    {
        this.model = model;
        Title = "DeskAcross";
        LoadIcon();
        MinWidth = 460; MinHeight = 460;
        Width = Math.Min(860, SystemParameters.WorkArea.Width);
        Height = Math.Min(720, SystemParameters.WorkArea.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SourceInitialized += (_, _) => UiTheme.ApplyTitleBarTheme(this, isDarkTheme);
        (heroTransportPill, heroTransportIcon) = CreateHeroPill(heroTransportText);
        ApplyAppearance(model.Settings.Appearance);
        errorDetails = new ScrollViewer { Content = error, MaxHeight = 76, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Content = BuildShell();
        device.SelectionChanged += async (_, _) =>
        {
            if (!loading) await model.SelectDeviceAsync(device.SelectedValue as string);
        };
        usbTransport.Content = UiTheme.IconButtonContent("\uECF0", new TextBlock { Text = "USB" }, 13);
        wifiTransport.Content = UiTheme.IconButtonContent("\uE701", new TextBlock { Text = "Wi-Fi" }, 13);
        var transportOptions = new WrapPanel();
        transportOptions.Children.Add(usbTransport);
        transportOptions.Children.Add(wifiTransport);
        transportPanel.Children.Add(transportLabel);
        transportPanel.Children.Add(transportOptions);
        usbTransport.Checked += async (_, _) => await SelectTransportAsync(false);
        wifiTransport.Checked += async (_, _) => await SelectTransportAsync(true);
        autoWifi.Checked += async (_, _) => await ChangeAutoWifiAsync(true);
        autoWifi.Unchecked += async (_, _) => await ChangeAutoWifiAsync(false);
        Closing += (_, e) => { if (Application.Current is App { Exiting: false }) { e.Cancel = true; Hide(); } };
        model.Changed += Render;
        Closed += (_, _) => model.Changed -= Render;
        BuildPages();
        UpdateResponsiveLayout(Width);
        LoadSettings();
        Render();
    }

    private async Task ChangeAutoWifiAsync(bool isEnabled)
    {
        if (loading) return;
        if (isEnabled && MessageBox.Show(this, T("This may briefly restart Android debugging and enables unencrypted ADB on the local network. The phone can keep that access enabled after this setting is off. Use only on trusted networks.", "Thao tác này có thể tạm khởi động lại gỡ lỗi Android và bật ADB không mã hóa qua mạng cục bộ. Điện thoại có thể vẫn cho phép truy cập sau khi tắt cài đặt này. Chỉ dùng trên mạng tin cậy."), "DeskAcross", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            loading = true; autoWifi.IsChecked = false; loading = false;
            return;
        }
        try { await model.SetAutoWifiAsync(isEnabled); }
        catch (Exception e) { model.Report(e); Render(); }
    }

    private async Task SelectTransportAsync(bool wireless)
    {
        if (loading) return;
        var selected = model.SelectedPhoneTransports.FirstOrDefault(d => AdbClient.IsWirelessSerial(d.Serial) == wireless);
        if (selected is not null) await model.SelectTransportAsync(selected.Serial);
    }

    private void Localize(string en, string vi, Action<string> update)
    {
        void Translate() => update(T(en, vi));
        translate.Add(Translate);
        Translate();
    }

    private TextBlock Caption(string en, string vi)
    {
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) };
        text.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        Localize(en, vi, value => text.Text = value);
        return text;
    }

    private Border CardGroup(string glyph, string en, string vi, UIElement content)
    {
        var title = new TextBlock();
        Localize(en, vi, value => title.Text = value);
        var stack = new StackPanel();
        stack.Children.Add(UiTheme.SectionHeader(glyph, title));
        stack.Children.Add(content);
        return UiTheme.Card(stack);
    }

    private StackPanel Page(string glyph, string en, string vi)
    {
        int index = pageViews.Count;
        var panel = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };
        var viewer = new ScrollViewer
        {
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed
        };
        pageViews.Add(viewer);
        pagesHost.Children.Add(viewer);

        var indicator = new Border
        {
            Width = 3,
            Height = 18,
            CornerRadius = new CornerRadius(1.5),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        indicator.SetResourceReference(Border.BackgroundProperty, "DeskBrandBrush");

        var icon = UiTheme.Glyph(glyph, 16);
        icon.Margin = new Thickness(0, 0, 10, 0);
        var label = new TextBlock { FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center };
        Localize(en, vi, value => label.Text = value);

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { indicator, icon, label }
        };
        var navBtn = new Button
        {
            Content = row,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(8, 9, 10, 9),
            Margin = new Thickness(0, 2, 0, 2),
            BorderThickness = new Thickness(0),
            MinHeight = 38
        };
        AutomationProperties.SetAutomationId(navBtn, $"Nav_{en}");
        Localize(en, vi, value => AutomationProperties.SetName(navBtn, value));
        navBtn.Click += (_, _) => SelectPage(index);

        navItems.Add(new(glyph, en, vi));
        navLabels.Add(label);
        navIndicators.Add(indicator);
        navButtons.Add(navBtn);
        if (navRail.Tag is StackPanel list) list.Children.Add(navBtn);

        return panel;
    }

    private FrameworkElement Field(string en, string vi, Control control, bool inline = false)
    {
        Panel field = inline ? new WrapPanel { VerticalAlignment = VerticalAlignment.Center } : new StackPanel();
        if (control is TextBox textBox)
        {
            textBox.Padding = new Thickness(10, 6, 10, 6);
            textBox.MinHeight = 34;
        }
        var label = new Label { Target = control, Padding = new Thickness(0, 4, 10, 4), VerticalAlignment = VerticalAlignment.Center };
        if (inline) label.Width = 220;
        Localize(en, vi, value =>
        {
            label.Content = value;
            AutomationProperties.SetName(control, value);
        });
        field.Children.Add(label);
        field.Children.Add(control);
        if (control is not TextBox input) return field;
        var note = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
        note.SetResourceReference(TextBlock.ForegroundProperty, "DeskErrorFg");
        AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
        validation.Add(input, note);
        input.TextChanged += (_, _) => ClearValidation(input);
        return new StackPanel { Children = { field, note } };
    }

    private void Check(StackPanel section, CheckBox control, string en, string vi, string? subtitleEn = null, string? subtitleVi = null)
    {
        var stack = new StackPanel();
        var title = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.Medium };
        Localize(en, vi, value =>
        {
            title.Text = value;
            AutomationProperties.SetName(control, value);
        });
        stack.Children.Add(title);
        if (subtitleEn is not null && subtitleVi is not null)
            stack.Children.Add(Caption(subtitleEn, subtitleVi));
        control.Content = stack;
        control.Margin = new Thickness(0, 6, 0, 6);
        section.Children.Add(control);
    }

    private Button Button(string en, string vi, Func<Task> action, string? glyph = null)
    {
        var textBlock = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var button = new Button
        {
            Margin = new Thickness(0, 8, 8, 0),
            MinHeight = 34,
            Padding = new Thickness(12, 6, 12, 6),
            Content = glyph is null ? textBlock : UiTheme.IconButtonContent(glyph, textBlock)
        };
        Localize(en, vi, text =>
        {
            textBlock.Text = text;
            AutomationProperties.SetName(button, text);
        });
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try { await action(); }
            catch (Exception e) { model.Report(e); }
            finally { button.IsEnabled = true; if (ReferenceEquals(button, connect)) UpdateConnectionActions(); }
        };
        return button;
    }

    private void BuildPages()
    {
        var connection = Page("\uE8EA", "Connection", "Kết nối");
        var controls = Page("\uE962", "Controls", "Điều khiển");
        var shortcuts = Page("\uE765", "Shortcuts", "Phím tắt");
        var general = Page("\uE713", "General", "Chung");

        // === CONNECTION PAGE ===
        // 1. Hero card
        var heroContent = new StackPanel();
        var accentStripe = new Border { Height = 3, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 0, 12) };
        accentStripe.SetResourceReference(Border.BackgroundProperty, "DeskBrandBrush");
        heroContent.Children.Add(accentStripe);

        var heroGrid = new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var heroInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        AutomationProperties.SetAutomationId(status, "SessionStatus");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Polite);
        status.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        heroInfo.Children.Add(status);

        var pillRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 4) };
        heroTransportPill.Margin = new Thickness(0, 0, 8, 0);
        pillRow.Children.Add(heroTransportPill);
        heroSubtitle.VerticalAlignment = VerticalAlignment.Center;
        heroSubtitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        pillRow.Children.Add(heroSubtitle);
        heroInfo.Children.Add(pillRow);

        Check(heroInfo, enabled, "Enable DeskAcross", "Bật DeskAcross");
        Grid.SetColumn(heroInfo, 0);
        heroGrid.Children.Add(heroInfo);

        Grid.SetColumn(heroGraphic, 1);
        heroGrid.Children.Add(heroGraphic);
        heroContent.Children.Add(heroGrid);
        connection.Children.Add(UiTheme.Card(heroContent, padding: new Thickness(16, 12, 16, 14), radius: 12));

        // 2. Next-step InfoBar & Error InfoBar
        nextStepIcon.Margin = new Thickness(0, 2, 10, 0);
        nextStepIcon.VerticalAlignment = VerticalAlignment.Top;
        nextStep.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        var nextGrid = new Grid();
        nextGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nextGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(nextStepIcon, 0);
        Grid.SetColumn(nextStep, 1);
        nextGrid.Children.Add(nextStepIcon);
        nextGrid.Children.Add(nextStep);
        nextStepBanner.Child = nextGrid;
        connection.Children.Add(nextStepBanner);

        errorBanner.SetResourceReference(Border.BackgroundProperty, "DeskErrorBg");
        errorBanner.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        var errorIcon = UiTheme.Glyph("\uEA39", 15, "DeskErrorFg");
        errorIcon.Margin = new Thickness(0, 2, 10, 0);
        errorIcon.VerticalAlignment = VerticalAlignment.Top;
        error.SetResourceReference(TextBlock.ForegroundProperty, "DeskErrorFg");
        var errGrid = new Grid();
        errGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        errGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(errorIcon, 0);
        Grid.SetColumn(errorDetails, 1);
        errGrid.Children.Add(errorIcon);
        errGrid.Children.Add(errorDetails);
        errorBanner.Child = errGrid;
        connection.Children.Add(errorBanner);

        // 3. Phone & Transport Card
        var phone = new StackPanel();
        AutomationProperties.SetAutomationId(device, "AndroidPhone");
        phone.Children.Add(Field("Android device", "Thiết bị Android", device));
        phone.Children.Add(transportPanel);
        var connectionActions = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        connect = Button("Connect", "Kết nối", model.ConnectAsync, glyph: "\uE703");
        AutomationProperties.SetAutomationId(connect, "ConnectPhone");
        connectionActions.Children.Add(connect);
        connectionActions.Children.Add(Button("Disconnect", "Ngắt kết nối", model.DisconnectAsync, glyph: "\uE711"));
        useDetectedDevice = Button("Use detected phone…", "Dùng điện thoại vừa phát hiện…", async () =>
        {
            var detected = model.DetectedPhone;
            if (detected is { } found && MessageBox.Show(this, T("A different phone is using this connection. Switch control to it?", "Một điện thoại khác đang dùng kết nối này. Chuyển quyền điều khiển sang máy đó?"), "DeskAcross", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                await model.UseDetectedDeviceAsync(found.Serial, found.Identity);
        }, glyph: "\uE8AB");
        connectionActions.Children.Add(useDetectedDevice);
        phone.Children.Add(connectionActions);
        phone.Children.Add(PhoneScreenControls());

        setupTools.Children.Add(Button("Open Android tools settings", "Mở cài đặt công cụ Android", () =>
        {
            SelectPage(3);
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() => adb.Focus()));
            return Task.CompletedTask;
        }, glyph: "\uEC7A"));
        phone.Children.Add(setupTools);

        var usbSteps = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        usbSteps.Children.Add(StepRow(1, "Open Settings → About phone and tap Build number 7 times.", "Mở Cài đặt → Giới thiệu điện thoại và chạm Số bản dựng 7 lần."));
        usbSteps.Children.Add(StepRow(2, "Enable USB debugging in Developer options.", "Bật Gỡ lỗi USB trong Tùy chọn nhà phát triển."));
        usbSteps.Children.Add(StepRow(3, "Plug in a USB data cable and tap Allow on your phone.", "Cắm cáp dữ liệu USB và bấm Cho phép trên điện thoại."));
        var usbHelp = new Expander { Margin = new Thickness(0, 10, 0, 0), Content = usbSteps };
        Localize("USB setup guide", "Hướng dẫn kết nối USB", value => usbHelp.Header = value);
        phone.Children.Add(usbHelp);
        connection.Children.Add(CardGroup("\uE8EA", "Phone & transport", "Điện thoại và kết nối", phone));

        // 4. Wi-Fi Card
        var wifi = new StackPanel();
        Check(wifi, autoWifi, "Automatically prepare Wi-Fi", "Tự chuẩn bị Wi-Fi",
            "Prepares wireless ADB over USB so you can unplug the cable later.",
            "Tự bật ADB không dây qua USB để bạn có thể rút cáp sau đó.");
        autoWifiBanner.SetResourceReference(Border.BackgroundProperty, "DeskInfoBg");
        autoWifiBanner.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        autoWifiStatus.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        autoWifiBanner.Child = autoWifiStatus;
        wifi.Children.Add(autoWifiBanner);

        var wireless = new WrapPanel();
        disconnectWifiButton = Button("Disconnect Wi-Fi", "Ngắt Wi-Fi", model.DisconnectWifiAsync, glyph: "\uE8CD");
        retryAutoWifiButton = Button("Retry Wi-Fi", "Thử lại Wi-Fi", model.RetryAutoWifiAsync, glyph: "\uE72C");
        resumeAutoWifiButton = Button("Reconnect Wi-Fi", "Kết nối lại Wi-Fi", model.ResumeAutoWifiAsync, glyph: "\uE701");
        restartAdbButton = Button("Restart ADB…", "Khởi động lại ADB…", async () =>
        {
            if (MessageBox.Show(this, T("This temporarily disconnects all devices and other apps using ADB. They may need to reconnect.", "Thao tác này tạm thời ngắt tất cả thiết bị và ứng dụng khác đang dùng ADB. Chúng có thể cần kết nối lại."), "DeskAcross", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                await model.RestartAdbAsync();
        }, glyph: "\uE777");
        wireless.Children.Add(disconnectWifiButton);
        wireless.Children.Add(retryAutoWifiButton);
        wireless.Children.Add(resumeAutoWifiButton);
        wireless.Children.Add(restartAdbButton);
        wifi.Children.Add(wireless);

        var manual = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        var endpoint = new WrapPanel();
        host.Width = 156; port.Width = 104;
        var addressField = Field("IPv4 address", "Địa chỉ IPv4", host);
        var portField = Field("Connection port", "Cổng kết nối", port);
        addressField.MaxWidth = 168;
        portField.MaxWidth = 160;
        addressField.Margin = portField.Margin = new Thickness(0, 0, 10, 0);
        endpoint.Children.Add(addressField); endpoint.Children.Add(portField);
        var connectWifi = Button("Connect Wi-Fi", "Kết nối Wi-Fi", () =>
        {
            if (!int.TryParse(port.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value is < 1 or > 65535)
            {
                Invalid(port, T("Enter a port from 1 to 65535.", "Nhập cổng từ 1 đến 65535."));
                return Task.CompletedTask;
            }
            try { AdbClient.WifiTarget(host.Text, value); }
            catch (ArgumentException)
            {
                Invalid(host, T("Enter all four parts of the IPv4 address.", "Nhập đủ bốn phần của địa chỉ IPv4."));
                return Task.CompletedTask;
            }
            return model.ConnectWifiAsync(host.Text, value);
        }, glyph: "\uE701");
        connectWifi.VerticalAlignment = VerticalAlignment.Bottom;
        connectWifi.Margin = new Thickness(0, 0, 0, 2);
        endpoint.Children.Add(connectWifi);
        manual.Children.Add(endpoint);
        manual.Children.Add(Caption(
            "Use the same Wi-Fi network. Enable automatic preparation over USB, or pair the phone outside DeskAcross.",
            "Dùng cùng mạng Wi-Fi. Bật tự chuẩn bị khi cắm USB, hoặc ghép đôi điện thoại bên ngoài DeskAcross."));
        var manualWifi = new Expander { Content = manual, Margin = new Thickness(0, 8, 0, 0) };
        Localize("Manual Wi-Fi", "Wi-Fi thủ công", value => manualWifi.Header = value);
        wifi.Children.Add(manualWifi);
        connection.Children.Add(CardGroup("\uE701", "Wi-Fi", "Wi-Fi", wifi));

        // === CONTROLS PAGE ===
        edge.Width = 140;
        var edges = Enum.GetValues<Edge>().Select(value => new ComboBoxItem { Tag = value }).ToArray();
        edge.ItemsSource = edges;
        edge.SelectedValuePath = nameof(ComboBoxItem.Tag);
        void TranslateEdges()
        {
            foreach (var item in edges)
                item.Content = (Edge)item.Tag switch
                {
                    Edge.Left => T("Left", "Trái"), Edge.Right => T("Right", "Phải"),
                    Edge.Top => T("Top", "Trên"), Edge.Bottom => T("Bottom", "Dưới"),
                    _ => item.Tag.ToString()
                };
        }
        translate.Add(TranslateEdges);
        TranslateEdges();
        var position = new StackPanel();
        position.Children.Add(EdgePreview());
        position.Children.Add(Field("Screen edge", "Cạnh màn hình", edge, inline: true));
        controls.Children.Add(CardGroup("\uE7F4", "Phone position", "Vị trí điện thoại", position));

        var mouse = new StackPanel();
        pointer.Width = scroll.Width = 76;
        AutomationProperties.SetAutomationId(pointerSlider, "PointerSpeedSlider");
        AutomationProperties.SetAutomationId(scrollSlider, "ScrollSpeedSlider");
        mouse.Children.Add(SpeedControl("Pointer speed (0.1–10)", "Tốc độ con trỏ (0.1–10)", pointer, pointerSlider));
        mouse.Children.Add(SpeedControl("Scroll speed (0.1–10)", "Tốc độ cuộn (0.1–10)", scroll, scrollSlider));
        Check(mouse, back, "Right click goes Back", "Chuột phải để quay lại",
            "Use right-click as Android Back navigation (turn off for standard right-click).",
            "Dùng chuột phải làm nút Quay lại trên Android (tắt để giữ chuột phải chuẩn).");
        Check(mouse, invert, "Invert scrolling", "Đảo hướng cuộn",
            "Flip vertical and horizontal wheel direction on Android.",
            "Đảo chiều cuộn dọc và ngang khi điều khiển Android.");
        controls.Children.Add(CardGroup("\uE962", "Mouse & scrolling", "Chuột và cuộn", mouse));

        var keyboard = new StackPanel();
        Check(keyboard, clipboard, "Share text clipboard", "Chia sẻ clipboard văn bản",
            "Sync copied text automatically when the pointer enters or leaves the phone.",
            "Tự động đồng bộ văn bản đã sao chép khi trỏ chuột đi qua giữa PC và điện thoại.");
        Check(keyboard, composed, "Composed text (Microsoft IME / UniKey)", "Nhập văn bản qua bộ gõ (Microsoft / UniKey)",
            "Shows a compact IME preview HUD while typing Vietnamese; commits on space or punctuation.",
            "Hiện khung xem trước gọn khi gõ tiếng Việt; gửi chữ sang điện thoại khi gõ dấu cách hoặc dấu câu.");
        controls.Children.Add(CardGroup("\uE765", "Keyboard & clipboard", "Bàn phím và clipboard", keyboard));

        // === SHORTCUTS PAGE ===
        var escapeRow = new DockPanel();
        var escapeKeys = UiTheme.Keycaps("Ctrl+Alt+Shift+Esc");
        DockPanel.SetDock(escapeKeys, Dock.Right);
        escapeRow.Children.Add(escapeKeys);
        var escapeInfo = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        var escapeTitle = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 13.5 };
        escapeTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Emergency return to PC", "Thoát khẩn cấp về PC", v => escapeTitle.Text = v);
        escapeInfo.Children.Add(escapeTitle);
        escapeInfo.Children.Add(Caption("Always restores local mouse and keyboard immediately.", "Luôn trả lại chuột và bàn phím cho PC ngay lập tức."));
        escapeRow.Children.Add(escapeInfo);
        shortcuts.Children.Add(UiTheme.Card(escapeRow));

        shortcuts.Children.Add(CardGroup("\uE700", "Android navigation", "Điều hướng Android", ShortcutRows(
            ("\uE80F", "Home", "Màn hình chính", "Alt+H"),
            ("\uE72B", "Back", "Quay lại", "Alt+B"),
            ("\uE7C4", "Recent apps", "Ứng dụng gần đây", "Alt+R"),
            ("\uE8AB", "Switch apps", "Chuyển ứng dụng", "Alt+Tab"),
            ("\uE962", "Back / Forward (mouse)", "Quay lại / Tiến (chuột)", "X1 / X2"),
            ("\uEA8F", "Notifications", "Thông báo", "Alt+N"))));
        shortcuts.Children.Add(CardGroup("\uE7F4", "Screen", "Màn hình", ShortcutRows(
            ("\uE708", "Sleep screen", "Tắt màn hình", "Alt+L"),
            ("\uE706", "Brightness", "Độ sáng", "Alt+←/→"))));
        shortcuts.Children.Add(CardGroup("\uE8D6", "Audio & media", "Âm thanh và media", ShortcutRows(
            ("\uE767", "Volume", "Âm lượng", "Alt+↑/↓"),
            ("\uE74F", "Mute", "Tắt tiếng", "Alt+M"),
            ("\uE768", "Play/pause", "Phát/tạm dừng", "Alt+P"))));

        // === GENERAL PAGE ===
        var preferences = new StackPanel();
        Check(preferences, startup, "Start with Windows", "Mở cùng Windows");
        language.Width = 148;
        preferences.Children.Add(Field("Language", "Ngôn ngữ", language, inline: true));
        preferences.Children.Add(AppearanceField());
        general.Children.Add(CardGroup("\uE713", "Preferences", "Tùy chọn", preferences));

        var tools = new StackPanel();
        adbStatusPill = CreateAdbPill();
        var adbPillRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        adbPillRow.Children.Add(adbStatusPill);
        tools.Children.Add(adbPillRow);
        tools.Children.Add(Field("ADB executable", "Đường dẫn ADB", adb));
        var chooseAdb = new WrapPanel();
        chooseAdb.Children.Add(Button("Choose adb.exe…", "Chọn adb.exe…", () =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "ADB|adb.exe", CheckFileExists = true };
            if (dialog.ShowDialog(this) == true) adb.Text = dialog.FileName;
            return Task.CompletedTask;
        }, glyph: "\uE8E5"));
        tools.Children.Add(chooseAdb);
        var toolsHelp = Caption("To install Android tools, download Platform Tools for Windows from Google, accept its terms, then select the ZIP.",
            "Để cài công cụ Android, tải Platform Tools cho Windows từ Google, chấp nhận điều khoản rồi chọn tệp ZIP.");
        toolsHelp.Margin = new Thickness(0, 6, 0, 2);
        tools.Children.Add(toolsHelp);
        var toolsActions = new WrapPanel();
        toolsActions.Children.Add(Button("Download Android tools from Google", "Tải công cụ Android từ Google", () =>
        {
            Process.Start(new ProcessStartInfo("https://developer.android.com/tools/releases/platform-tools") { UseShellExecute = true });
            return Task.CompletedTask;
        }, glyph: "\uE896"));
        toolsActions.Children.Add(Button("Select Platform Tools ZIP…", "Chọn tệp ZIP Platform Tools…", InstallAdbAsync, glyph: "\uE8F1"));
        tools.Children.Add(toolsActions);
        general.Children.Add(CardGroup("\uEC7A", "Android tools", "Công cụ Android", tools));

        var aboutGrid = new DockPanel { LastChildFill = true };
        var updateBtn = Button("Check for updates", "Kiểm tra bản cập nhật", CheckUpdatesAsync, glyph: "\uE895");
        updateBtn.Margin = new Thickness(12, 0, 0, 0);
        updateBtn.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(updateBtn, Dock.Right);
        aboutGrid.Children.Add(updateBtn);

        var aboutIdentity = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        aboutIdentity.Children.Add(UiArtwork.LoadLogo(44));
        var aboutText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var aboutTitle = new TextBlock { Text = $"DeskAcross {GetVersionText()}", FontSize = 14.5, FontWeight = FontWeights.SemiBold };
        aboutTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        aboutText.Children.Add(aboutTitle);
        aboutText.Children.Add(Caption("Windows 11 x64 experimental host", "Phiên bản thử nghiệm cho Windows 11 x64"));
        aboutIdentity.Children.Add(aboutText);
        aboutGrid.Children.Add(aboutIdentity);
        general.Children.Add(UiTheme.Card(aboutGrid));

        SelectPage(0);
    }

    private Border CreateAdbPill()
    {
        adbPillIcon.Margin = new Thickness(0, 0, 6, 0);
        adbPillText.FontSize = 12;
        adbPillText.FontWeight = FontWeights.SemiBold;
        adbPillText.VerticalAlignment = VerticalAlignment.Center;
        var pill = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { adbPillIcon, adbPillText } }
        };
        return pill;
    }

    private FrameworkElement StepRow(int step, string en, string vi)
    {
        var badgeText = new TextBlock
        {
            Text = step.ToString(CultureInfo.InvariantCulture),
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        badgeText.SetResourceReference(TextBlock.ForegroundProperty, "DeskNavActiveFg");
        var badge = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Child = badgeText
        };
        badge.SetResourceReference(Border.BackgroundProperty, "DeskNavActiveBg");
        var caption = Caption(en, vi);
        caption.Margin = new Thickness(0, 1, 0, 0);
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(badge, 0);
        Grid.SetColumn(caption, 1);
        grid.Children.Add(badge);
        grid.Children.Add(caption);
        return grid;
    }

    private FrameworkElement SpeedControl(string en, string vi, TextBox input, Slider slider)
    {
        var label = new Label { Target = input, Padding = new Thickness(0, 2, 0, 4) };
        Localize(en, vi, value =>
        {
            label.Content = value;
            AutomationProperties.SetName(input, value);
            AutomationProperties.SetName(slider, value);
        });

        input.Padding = new Thickness(8, 5, 8, 5);
        input.MinHeight = 32;
        input.VerticalAlignment = VerticalAlignment.Center;

        slider.ValueChanged += (_, e) =>
        {
            if (loading || syncingSpeed) return;
            syncingSpeed = true;
            input.Text = e.NewValue.ToString("0.0", CultureInfo.InvariantCulture);
            syncingSpeed = false;
        };
        input.TextChanged += (_, _) =>
        {
            ClearValidation(input);
            if (loading || syncingSpeed) return;
            if (TrySpeed(input.Text, out double parsed))
            {
                syncingSpeed = true;
                slider.Value = parsed;
                syncingSpeed = false;
            }
        };

        var row = new Grid { Margin = new Thickness(0, 0, 0, 2) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        slider.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(slider, 0);
        Grid.SetColumn(input, 1);
        row.Children.Add(slider);
        row.Children.Add(input);

        var note = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 2, 0, 4), Visibility = Visibility.Collapsed };
        note.SetResourceReference(TextBlock.ForegroundProperty, "DeskErrorFg");
        AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
        validation.Add(input, note);

        return new StackPanel { Margin = new Thickness(0, 0, 0, 8), Children = { label, row, note } };
    }

    private StackPanel ShortcutRows(params (string Glyph, string En, string Vi, string Keys)[] rows)
    {
        var panel = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            var (glyph, en, vi, keys) = rows[i];
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 6) };
            var caps = UiTheme.Keycaps(keys);
            DockPanel.SetDock(caps, Dock.Right);
            row.Children.Add(caps);

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var icon = UiTheme.Glyph(glyph, 14, "DeskBrandAccent");
            icon.Margin = new Thickness(0, 0, 10, 0);
            var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontSize = 13.5 };
            text.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
            Localize(en, vi, v => text.Text = v);
            left.Children.Add(icon);
            left.Children.Add(text);
            row.Children.Add(left);
            panel.Children.Add(row);

            if (i < rows.Length - 1)
            {
                var divider = new Border { Height = 1, Margin = new Thickness(24, 0, 0, 0) };
                divider.SetResourceReference(Border.BackgroundProperty, "DeskDivider");
                panel.Children.Add(divider);
            }
        }
        return panel;
    }

    private static string GetVersionText()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string raw = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString(3) ?? "";
        int plus = raw.IndexOf('+');
        return plus > 0 ? raw[..plus] : raw;
    }

    private async Task InstallAdbAsync()
    {
        if (ManagedAdb.ExistingAdb(model.Settings.AdbPath) || ManagedAdb.ExistingAdb(adb.Text.Trim()))
        {
            MessageBox.Show(T("Android tools are already configured. Your existing tools will be kept.",
                              "Công cụ Android đã được thiết lập. Công cụ hiện có sẽ được giữ nguyên."), "DeskAcross");
            return;
        }
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "ZIP|*.zip", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            string installed = await Task.Run(() => PlatformToolsArchive.InstallAsync(dialog.FileName, ManagedAdb.Root,
                ManagedAdb.VerifyGoogleAsync, ManagedAdb.EnsureCompatibleAsync));
            await model.ApplyAsync(model.Settings with { AdbPath = installed, PreferredSerial = model.SelectedSerial });
            adb.Text = model.Settings.AdbPath;
            missingAdb = !ManagedAdb.ExistingAdb(model.Settings.AdbPath);
            Render();
        }
        catch (InvalidOperationException)
        {
            throw new InvalidOperationException(T("The existing Android tools are incompatible. Close the other tools and try again.",
                                                  "Công cụ Android đang chạy không tương thích. Hãy đóng công cụ khác rồi thử lại."));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException(T("Could not verify the Android tools ZIP. Download it from Google and try again.",
                                                  "Không thể xác minh tệp ZIP công cụ Android. Hãy tải từ Google và thử lại."));
        }
    }

    private async Task CheckUpdatesAsync()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string version = assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .OfType<AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString(3) ?? "";
        Uri? url;
        try { url = await ReleaseChecker.CheckWindowsAsync(version); }
        catch (InvalidOperationException)
        {
            throw new InvalidOperationException(T("GitHub limited or refused the request. Try again later.",
                                                  "GitHub đã giới hạn hoặc từ chối yêu cầu. Hãy thử lại sau."));
        }
        catch (Exception error) when (error is System.Net.Http.HttpRequestException or System.Text.Json.JsonException or IOException or OperationCanceledException)
        {
            throw new InvalidOperationException(T("Could not check for updates. Check your connection and try again.",
                                                  "Không thể kiểm tra cập nhật. Hãy kiểm tra kết nối và thử lại."));
        }
        if (url is null)
        {
            MessageBox.Show(T("No newer stable Windows release found.", "Không tìm thấy bản Windows ổn định mới hơn."), "DeskAcross");
            return;
        }
        if (MessageBox.Show(T("A new Windows version is available. Open the download page?",
                              "Đã có phiên bản Windows mới. Mở trang tải về?"), "DeskAcross", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
    }

    private void LoadSettings()
    {
        var value = model.Settings;
        loading = true;
        appearance.SelectedIndex = value.Appearance switch { "light" => 1, "dark" => 2, _ => 0 };
        ApplyAppearance(value.Appearance);
        missingAdb = !ManagedAdb.ExistingAdb(value.AdbPath);
        adb.Text = value.AdbPath;
        pointer.Text = value.PointerSpeed.ToString(CultureInfo.InvariantCulture);
        pointerSlider.Value = Math.Clamp(value.PointerSpeed, 0.1, 10);
        scroll.Text = value.ScrollSpeed.ToString(CultureInfo.InvariantCulture);
        scrollSlider.Value = Math.Clamp(value.ScrollSpeed, 0.1, 10);
        edge.SelectedValue = value.Edge;
        enabled.IsChecked = value.Enabled; back.IsChecked = value.RightClickIsBack; invert.IsChecked = value.InvertScroll;
        clipboard.IsChecked = value.ShareClipboard; composed.IsChecked = value.ComposedText;
        startup.IsChecked = value.StartWithWindows; language.SelectedIndex = value.Language == "vi" ? 1 : 0;
        loading = false;
    }

    private async Task ApplyAsync()
    {
        if (!ReadSpeed(pointer, out double pointerSpeed) || !ReadSpeed(scroll, out double scrollSpeed)) return;
        if (string.IsNullOrWhiteSpace(adb.Text))
        {
            Invalid(adb, T("Choose adb.exe or enter its path.", "Chọn adb.exe hoặc nhập đường dẫn."), generalTab: true);
            return;
        }
        await model.ApplyAsync(model.Settings with
        {
            Appearance = appearance.SelectedIndex switch { 1 => "light", 2 => "dark", _ => "system" },
            AdbPath = adb.Text.Trim(), PointerSpeed = pointerSpeed, ScrollSpeed = scrollSpeed,
            Edge = edge.SelectedValue is Edge selected ? selected : Edge.Right,
            Enabled = enabled.IsChecked == true, RightClickIsBack = back.IsChecked == true,
            InvertScroll = invert.IsChecked == true, ShareClipboard = clipboard.IsChecked == true,
            ComposedText = composed.IsChecked == true, StartWithWindows = startup.IsChecked == true,
            PreferredSerial = model.SelectedSerial, Language = language.SelectedIndex == 1 ? "vi" : "en"
        });
        foreach (var update in translate) update();
        LoadSettings(); Render();
    }

    private void Render()
    {
        string key = model.Settings.Language + "\n" + model.SelectedSerial + "\n" + string.Join('\n', model.Devices.Select(d => d.Serial + d.State + d.Description));
        loading = true;
        if (key != devicesKey || device.ItemsSource is null)
        {
            var choices = model.Devices.Select(d =>
            {
                string transport = AdbClient.IsWirelessSerial(d.Serial) ? "Wi-Fi" : "USB";
                string state = d.State switch
                {
                    "device" => T("authorized", "đã cấp quyền"),
                    "unauthorized" => T("approval needed", "chờ cấp quyền"),
                    "offline" => T("offline", "ngoại tuyến"),
                    _ => d.State
                };
                string name = d.Description == d.Serial ? d.Serial : $"{d.Description} · {d.Serial}";
                return new DeviceChoice(d.Serial, $"{transport} · {state} · {name}");
            }).ToList();
            if (model.SelectedSerial is { } serial && choices.All(d => d.Serial != serial))
                choices.Add(new(serial, $"{serial} — {T("unavailable", "chưa sẵn sàng")}"));
            device.ItemsSource = choices;
            devicesKey = key;
        }
        device.SelectedValue = model.SelectedSerial;
        transportPanel.Visibility = model.SelectedHasBothTransports ? Visibility.Visible : Visibility.Collapsed;
        transportPanel.IsEnabled = model.Settings.Enabled;
        transportLabel.Text = T("Transport", "Phương thức kết nối");
        usbTransport.IsChecked = model.SelectedSerial is { } usb && !AdbClient.IsWirelessSerial(usb);
        wifiTransport.IsChecked = model.SelectedSerial is { } wifi && AdbClient.IsWirelessSerial(wifi);
        autoWifi.IsChecked = model.Settings.AutoPrepareWifi;
        loading = false;
        if (useDetectedDevice is not null) useDetectedDevice.Visibility = model.DetectedDifferentDevice ? Visibility.Visible : Visibility.Collapsed;
        bool selectedWifi = model.SelectedSerial is { } selected && AdbClient.IsWirelessSerial(selected);
        if (disconnectWifiButton is not null) disconnectWifiButton.Visibility = selectedWifi ? Visibility.Visible : Visibility.Collapsed;
        if (retryAutoWifiButton is not null) retryAutoWifiButton.Visibility = (model.WifiRouteUnavailable || model.AutoWifiStatus == "Wi-Fi could not be prepared") && !model.AutoWifiInProgress ? Visibility.Visible : Visibility.Collapsed;
        if (resumeAutoWifiButton is not null) resumeAutoWifiButton.Visibility = model.CanResumeAutoWifi ? Visibility.Visible : Visibility.Collapsed;
        if (restartAdbButton is not null) restartAdbButton.Visibility = model.AutoWifiStatus == "Wi-Fi could not be prepared" && !model.AutoWifiInProgress ? Visibility.Visible : Visibility.Collapsed;
        autoWifiStatus.Text = model.AutoWifiStatus switch
        {
            "No route to host" => T("No route to host. Check that both devices are on the same network, then retry Wi-Fi.", "Không có đường kết nối. Kiểm tra hai thiết bị cùng mạng rồi thử lại Wi-Fi."),
            "Preparing Wi-Fi" => T("Preparing Wi-Fi…", "Đang chuẩn bị Wi-Fi…"),
            "Wi-Fi could not be prepared" => T("Wi-Fi could not be prepared. Check the phone and network.", "Không thể chuẩn bị Wi-Fi. Hãy kiểm tra điện thoại và mạng."),
            "Wi-Fi will be prepared after control returns" => T("Wi-Fi will be prepared after control returns to the PC.", "Wi-Fi sẽ được chuẩn bị sau khi trả điều khiển về PC."),
            _ => ""
        };
        string headline = model.Settings.Language == "vi" ? model.Status switch
        {
            "Starting" => "Đang khởi động", "Disabled" => "Đã tắt", "No authorized device" => "Chưa có thiết bị được cấp quyền",
            "Ready" => "Sẵn sàng", "Selected device unavailable" => "Thiết bị đã chọn chưa sẵn sàng", "Connecting" => "Đang kết nối", "Connected" => "Đã kết nối",
            "Reconnecting" => "Đang kết nối lại",
            "Restarting ADB" => "Đang khởi động lại ADB",
            "Switched to Wi-Fi" => "Đã tự chuyển sang Wi-Fi", "Switched to USB" => "Đã tự chuyển sang USB",
            "Controlling Android" => "Đang điều khiển Android", "Disconnected" => "Đã ngắt kết nối", "Error" => "Có lỗi", _ => model.Status
        } : model.Status;
        if (model.Connected && model.Status == "Connected" && model.SelectedSerial is { } active)
            headline += AdbClient.IsWirelessSerial(active) ? " · Wi-Fi" : " · USB";
        if (model.PhoneScreenOpen) headline += T(" · Phone screen open", " · Đang mở màn hình điện thoại");
        Announce(status, headline);

        var selectedDevice = model.Devices.FirstOrDefault(d => d.Serial == model.SelectedSerial);
        heroSubtitle.Text = selectedDevice is not null
            ? (selectedDevice.Description == selectedDevice.Serial ? selectedDevice.Serial : $"{selectedDevice.Description} ({selectedDevice.Serial})")
            : model.SelectedSerial ?? T("No device selected", "Chưa chọn thiết bị");

        errorBanner.Visibility = string.IsNullOrEmpty(model.Error) ? Visibility.Collapsed : Visibility.Visible;
        Announce(error, model.Error ?? "");
        setupTools.Visibility = missingAdb ? Visibility.Visible : Visibility.Collapsed;
        UpdateAdbStatusPill();
        UpdateConnectionActions();
        autoWifiBanner.Visibility = string.IsNullOrEmpty(autoWifiStatus.Text) ? Visibility.Collapsed : Visibility.Visible;
        UpdateWifiSummary();
    }

    private void UpdateAdbStatusPill()
    {
        if (adbStatusPill is null) return;
        if (missingAdb)
        {
            adbPillIcon.Text = "\uE7BA";
            adbPillText.Text = T("ADB not found — install or select adb.exe", "Chưa tìm thấy ADB — hãy cài hoặc chọn adb.exe");
            UiTheme.UpdatePillColors(adbStatusPill, adbPillIcon, adbPillText, "DeskWarnBg", "DeskWarnFg");
        }
        else
        {
            adbPillIcon.Text = "\uE73E";
            adbPillText.Text = T("Android tools ready", "Công cụ Android sẵn sàng");
            UiTheme.UpdatePillColors(adbStatusPill, adbPillIcon, adbPillText, "DeskSuccessBg", "DeskSuccessFg");
        }
    }

    private void UpdateWifiSummary()
    {
        backgroundWifiStatus.Text = autoWifiStatus.Text;
        backgroundWifiBanner.Visibility = activePageIndex > 0 && !string.IsNullOrEmpty(backgroundWifiStatus.Text)
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LoadIcon()
    {
        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                using var ico = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (ico != null)
                {
                    Icon = Imaging.CreateBitmapSourceFromHIcon(
                        ico.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                }
            }
        }
        catch { }
    }
}
