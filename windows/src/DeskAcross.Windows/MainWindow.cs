using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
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
    private readonly Border autoWifiBanner = new() { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(16, 0, 16, 10), Visibility = Visibility.Collapsed };
    private readonly CheckBox autoWifi = new();
    private readonly StackPanel transportPanel = new();
    private readonly TextBlock transportLabel = new() { FontWeight = FontWeights.Medium };
    private readonly RadioButton usbTransport = new() { GroupName = "PhoneTransport", Margin = new Thickness(0, 0, 2, 0) };
    private readonly RadioButton wifiTransport = new() { GroupName = "PhoneTransport" };
    private Button? useDetectedDevice;
    private Button? disconnectWifiButton;
    private Button? retryAutoWifiButton, restartAdbButton, resumeAutoWifiButton;
    private readonly ComboBox device = new() { DisplayMemberPath = "Label", SelectedValuePath = "Serial", MinHeight = 34 };
    private readonly TextBox adb = new(), pointer = new(), scroll = new(), host = new(), port = new() { Text = "5555" };
    private readonly Slider pointerSlider = new() { Width = 148, Minimum = 0.1, Maximum = 10, TickFrequency = 0.1, IsSnapToTickEnabled = true, SmallChange = 0.1, LargeChange = 0.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly Slider scrollSlider = new() { Width = 148, Minimum = 0.1, Maximum = 10, TickFrequency = 0.1, IsSnapToTickEnabled = true, SmallChange = 0.1, LargeChange = 0.5, VerticalAlignment = VerticalAlignment.Center };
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
        Width = Math.Min(880, SystemParameters.WorkArea.Width);
        Height = Math.Min(730, SystemParameters.WorkArea.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 36,
            ResizeBorderThickness = new Thickness(5),
            GlassFrameThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });
        SourceInitialized += (_, _) => { UiTheme.ApplyTitleBarTheme(this, isDarkTheme); UpdateWindowChromeState(); };
        StateChanged += (_, _) => UpdateWindowChromeState();
        (heroTransportPill, heroTransportIcon) = CreateHeroPill(heroTransportText);
        ApplyAppearance(model.Settings.Appearance);
        errorDetails = new ScrollViewer { Content = error, MaxHeight = 76, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Content = BuildShell();
        device.SelectionChanged += async (_, _) =>
        {
            if (!loading) await model.SelectDeviceAsync(device.SelectedValue as string);
        };
        UiTheme.ApplySegmentedRadio(usbTransport);
        UiTheme.ApplySegmentedRadio(wifiTransport);
        usbTransport.Content = UiTheme.IconButtonContent("\uECF0", new TextBlock { Text = "USB", FontSize = 12.5, FontWeight = FontWeights.Medium }, 12.5);
        wifiTransport.Content = UiTheme.IconButtonContent("\uE701", new TextBlock { Text = "Wi-Fi", FontSize = 12.5, FontWeight = FontWeights.Medium }, 12.5);
        var segmentedTrack = new Border
        {
            CornerRadius = new CornerRadius(7),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(3),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { usbTransport, wifiTransport } }
        };
        segmentedTrack.SetResourceReference(Border.BackgroundProperty, "DeskTrackBg");
        segmentedTrack.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        var transportLeft = new StackPanel();
        transportLabel.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        transportLeft.Children.Add(transportLabel);
        transportLeft.Children.Add(Caption("Switch between cable and wireless.", "Chuyển giữa cáp USB và không dây."));
        transportPanel.Children.Add(UiTheme.SettingsDivider());
        transportPanel.Children.Add(UiTheme.SettingsRow("\uE701", transportLeft, segmentedTrack));

        usbTransport.Checked += async (_, _) => await SelectTransportAsync(false);
        wifiTransport.Checked += async (_, _) => await SelectTransportAsync(true);
        autoWifi.Checked += async (_, _) => await ChangeAutoWifiAsync(true);
        autoWifi.Unchecked += async (_, _) => await ChangeAutoWifiAsync(false);
        Closing += (_, e) => { if (Application.Current is App { Exiting: false }) { e.Cancel = true; Hide(); } };
        model.Changed += Render;
        Closed += (_, _) => { savedToastTimer.Stop(); model.Changed -= Render; };
        BuildPages();
        UpdateResponsiveLayout(Width);
        LoadSettings();
        if (adbExpander is not null) adbExpander.IsExpanded = missingAdb;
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
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 2, 0, 0) };
        text.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        Localize(en, vi, value => text.Text = value);
        return text;
    }

    private TextBlock SectionHeading(string en, string vi)
    {
        var title = new TextBlock();
        Localize(en, vi, value => title.Text = value);
        return UiTheme.SectionTitle(title);
    }

    private StackPanel Page(string glyph, string en, string vi)
    {
        int index = pageViews.Count;
        var panel = new StackPanel
        {
            MaxWidth = 680,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(24, 14, 24, 24)
        };
        var pageTitle = new TextBlock();
        Localize(en, vi, value => pageTitle.Text = value);
        panel.Children.Add(UiTheme.PageTitle(pageTitle));

        var viewer = new ScrollViewer
        {
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed
        };
        pageViews.Add(viewer);
        pagePanels.Add(panel);
        pagesHost.Children.Add(viewer);

        var indicator = new Border
        {
            Width = 3,
            Height = 16,
            CornerRadius = new CornerRadius(1.5),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        indicator.SetResourceReference(Border.BackgroundProperty, "DeskBrandAccent");

        var icon = UiTheme.Glyph(glyph, 15.5);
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
            MinHeight = 36
        };
        UiTheme.ApplyNavButton(navBtn);
        AutomationProperties.SetAutomationId(navBtn, $"Nav_{en}");
        Localize(en, vi, value => AutomationProperties.SetName(navBtn, value));
        navBtn.Click += (_, _) => SelectPage(index);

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

    private Grid ToggleRow(string glyph, CheckBox control, string en, string vi, string? subtitleEn = null, string? subtitleVi = null)
    {
        UiTheme.ApplyToggleSwitch(control);
        var stack = new StackPanel();
        var title = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.Medium };
        title.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize(en, vi, value =>
        {
            title.Text = value;
            AutomationProperties.SetName(control, value);
        });
        stack.Children.Add(title);
        if (subtitleEn is not null && subtitleVi is not null)
            stack.Children.Add(Caption(subtitleEn, subtitleVi));
        return UiTheme.SettingsRow(glyph, stack, control);
    }

    private Button Button(string en, string vi, Func<Task> action, string? glyph = null)
    {
        var textBlock = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var button = new Button
        {
            Margin = new Thickness(0, 6, 8, 0),
            MinHeight = 32,
            Padding = new Thickness(12, 5, 12, 5),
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
        var heroTop = new Grid { Margin = new Thickness(20, 16, 20, 16) };
        heroTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heroTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var heroInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        AutomationProperties.SetAutomationId(status, "SessionStatus");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Polite);
        status.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        heroInfo.Children.Add(status);

        var pillRow = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        heroTransportPill.Margin = new Thickness(0, 0, 8, 0);
        pillRow.Children.Add(heroTransportPill);
        heroSubtitle.VerticalAlignment = VerticalAlignment.Center;
        heroSubtitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        pillRow.Children.Add(heroSubtitle);
        heroInfo.Children.Add(pillRow);

        Grid.SetColumn(heroInfo, 0);
        heroTop.Children.Add(heroInfo);
        Grid.SetColumn(heroGraphic, 1);
        heroTop.Children.Add(heroGraphic);

        var enableRow = ToggleRow("\uE7E8", enabled, "Enable DeskAcross", "Bật DeskAcross",
            "Push cursor off the screen edge to control your phone.",
            "Đẩy chuột qua cạnh màn hình để điều khiển điện thoại.");
        connection.Children.Add(UiTheme.SettingsCard(heroTop, enableRow));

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

        // Device & Transport card
        connection.Children.Add(SectionHeading("Device", "Thiết bị"));
        var deviceBlock = new StackPanel { Margin = new Thickness(16, 12, 16, 12) };
        AutomationProperties.SetAutomationId(device, "AndroidPhone");
        deviceBlock.Children.Add(Field("Phone", "Điện thoại", device));
        var connectionActions = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        connect = Button("Connect", "Kết nối", model.ConnectAsync, glyph: "\uE703");
        AutomationProperties.SetAutomationId(connect, "ConnectPhone");
        connectionActions.Children.Add(connect);
        disconnectButton = Button("Disconnect", "Ngắt kết nối", model.DisconnectAsync, glyph: "\uE711");
        connectionActions.Children.Add(disconnectButton);
        useDetectedDevice = Button("Use detected phone…", "Dùng điện thoại vừa phát hiện…", async () =>
        {
            var detected = model.DetectedPhone;
            if (detected is { } found && MessageBox.Show(this, T("A different phone is using this connection. Switch control to it?", "Một điện thoại khác đang dùng kết nối này. Chuyển quyền điều khiển sang máy đó?"), "DeskAcross", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                await model.UseDetectedDeviceAsync(found.Serial, found.Identity);
        }, glyph: "\uE8AB");
        connectionActions.Children.Add(useDetectedDevice);
        deviceBlock.Children.Add(connectionActions);

        setupTools.Children.Add(Button("Set up Android tools…", "Cài đặt công cụ Android…", () =>
        {
            SelectPage(3);
            if (adbExpander is not null) adbExpander.IsExpanded = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() => adb.Focus()));
            return Task.CompletedTask;
        }, glyph: "\uEC7A"));
        deviceBlock.Children.Add(setupTools);

        var usbSteps = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        usbSteps.Children.Add(StepRow(1, "Open Settings → About phone and tap Build number 7 times.", "Mở Cài đặt → Giới thiệu điện thoại và chạm Số bản dựng 7 lần."));
        usbSteps.Children.Add(StepRow(2, "Turn on USB debugging in Developer options.", "Bật Gỡ lỗi USB trong Tùy chọn nhà phát triển."));
        usbSteps.Children.Add(StepRow(3, "Plug in a USB cable and tap Allow on your phone.", "Cắm cáp USB và bấm Cho phép trên điện thoại."));
        var usbHelp = new Expander { Margin = new Thickness(16, 10, 16, 12), Content = usbSteps };
        Localize("How to connect via USB", "Hướng dẫn kết nối USB", value => usbHelp.Header = value);

        var deviceCardStack = new StackPanel();
        deviceCardStack.Children.Add(deviceBlock);
        deviceCardStack.Children.Add(transportPanel);
        deviceCardStack.Children.Add(UiTheme.SettingsDivider());
        deviceCardStack.Children.Add(PhoneScreenControls());
        deviceCardStack.Children.Add(UiTheme.SettingsDivider());
        deviceCardStack.Children.Add(usbHelp);
        connection.Children.Add(UiTheme.Card(deviceCardStack, padding: new Thickness(0), margin: new Thickness(0, 0, 0, 10), radius: 8));

        // Wi-Fi card
        connection.Children.Add(SectionHeading("Wi-Fi", "Wi-Fi"));
        var wifiStack = new StackPanel();
        wifiStack.Children.Add(ToggleRow("\uE701", autoWifi, "Auto Wi-Fi", "Tự kết nối Wi-Fi",
            "Go wireless automatically after plugging in USB.",
            "Tự chuẩn bị Wi-Fi khi cắm cáp để rút dây dùng không dây."));

        autoWifiBanner.SetResourceReference(Border.BackgroundProperty, "DeskInfoBg");
        autoWifiBanner.SetResourceReference(Border.BorderBrushProperty, "DeskCardBorder");
        autoWifiStatus.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        autoWifiBanner.Child = autoWifiStatus;
        wifiStack.Children.Add(autoWifiBanner);

        var wireless = new WrapPanel { Margin = new Thickness(16, 0, 16, 10) };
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
        wifiStack.Children.Add(wireless);

        var manual = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        var endpoint = new WrapPanel();
        host.Width = 156; port.Width = 104;
        var addressField = Field("IP address", "Địa chỉ IP", host);
        var portField = Field("Port", "Cổng", port);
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
            "Connect manually using your phone's Wi-Fi IP and port.",
            "Kết nối thủ công bằng IP và cổng Wi-Fi trên điện thoại."));
        var manualWifi = new Expander { Content = manual, Margin = new Thickness(16, 10, 16, 12) };
        Localize("Manual Wi-Fi", "Kết nối Wi-Fi thủ công", value => manualWifi.Header = value);
        wifiStack.Children.Add(UiTheme.SettingsDivider());
        wifiStack.Children.Add(manualWifi);
        connection.Children.Add(UiTheme.Card(wifiStack, padding: new Thickness(0), margin: new Thickness(0, 0, 0, 10), radius: 8));

        // === CONTROLS PAGE ===
        controls.Children.Add(SectionHeading("Phone position", "Vị trí điện thoại"));
        edge.Width = 136;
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

        var edgeTitle = new TextBlock { FontWeight = FontWeights.Medium };
        edgeTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Edge", "Vị trí", v =>
        {
            edgeTitle.Text = v;
            AutomationProperties.SetName(edge, v);
        });
        controls.Children.Add(UiTheme.SettingsCard(EdgePreview(), UiTheme.SettingsRow("\uE7F4", edgeTitle, edge)));

        controls.Children.Add(SectionHeading("Mouse & scrolling", "Chuột và cuộn"));
        pointer.Width = scroll.Width = 60;
        AutomationProperties.SetAutomationId(pointerSlider, "PointerSpeedSlider");
        AutomationProperties.SetAutomationId(scrollSlider, "ScrollSpeedSlider");
        controls.Children.Add(UiTheme.SettingsCard(
            SpeedControl("\uE962", "Pointer speed", "Tốc độ con trỏ", pointer, pointerSlider),
            SpeedControl("\uE8CB", "Scroll speed", "Tốc độ cuộn", scroll, scrollSlider),
            ToggleRow("\uE72B", back, "Right-click goes Back", "Chuột phải để quay lại",
                "Works like Android's Back button.",
                "Dùng như nút Quay lại trên điện thoại."),
            ToggleRow("\uE8AB", invert, "Natural scrolling", "Đảo chiều cuộn",
                "Reverse scroll wheel direction.",
                "Đảo ngược hướng lăn chuột.")));

        controls.Children.Add(SectionHeading("Keyboard & clipboard", "Bàn phím và bộ nhớ tạm"));
        controls.Children.Add(UiTheme.SettingsCard(
            ToggleRow("\uE77F", clipboard, "Shared clipboard", "Chia sẻ bộ nhớ tạm",
                "Copy on PC, paste on phone (and back).",
                "Copy ở PC, dán sang điện thoại và ngược lại."),
            ToggleRow("\uE765", composed, "Vietnamese & IME typing", "Gõ tiếng Việt (UniKey / Telex)",
                "Shows a small bar for smooth accented typing.",
                "Hiện thanh gõ nhỏ giúp gõ dấu tiếng Việt chuẩn xác.")));

        // === SHORTCUTS PAGE ===
        var escapeInfo = new StackPanel();
        var escapeTitle = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 13.5 };
        escapeTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Emergency return to PC", "Thoát khẩn cấp về PC", v => escapeTitle.Text = v);
        escapeInfo.Children.Add(escapeTitle);
        escapeInfo.Children.Add(Caption("Instantly brings your mouse and keyboard back to Windows.", "Đưa chuột và bàn phím quay lại Windows ngay lập tức."));
        shortcuts.Children.Add(UiTheme.SettingsCard(UiTheme.SettingsRow("\uE72B", escapeInfo, UiTheme.Keycaps("Ctrl+Alt+Shift+Esc"))));

        shortcuts.Children.Add(SectionHeading("Navigation", "Điều hướng"));
        shortcuts.Children.Add(ShortcutGridCard(
            ("\uE80F", "Home", "Màn hình chính", "Alt+H"),
            ("\uE72B", "Back", "Quay lại", "Alt+B"),
            ("\uE7C4", "Recent apps", "Ứng dụng gần đây", "Alt+R"),
            ("\uE8AB", "Switch apps", "Chuyển ứng dụng", "Alt+Tab"),
            ("\uE962", "Back / Forward", "Quay lại / Tiến", "X1 / X2"),
            ("\uEA8F", "Notifications", "Thông báo", "Alt+N")));

        shortcuts.Children.Add(SectionHeading("Screen & audio", "Màn hình & âm thanh"));
        shortcuts.Children.Add(ShortcutGridCard(
            ("\uE708", "Sleep screen", "Tắt màn hình", "Alt+L"),
            ("\uE706", "Brightness", "Độ sáng", "Alt+←/→"),
            ("\uE767", "Volume", "Âm lượng", "Alt+↑/↓"),
            ("\uE74F", "Mute", "Tắt tiếng", "Alt+M"),
            ("\uE768", "Play / pause", "Phát / tạm dừng", "Alt+P")));

        // === GENERAL PAGE ===
        general.Children.Add(SectionHeading("Preferences", "Tùy chọn"));
        language.Width = 148;
        var langTitle = new TextBlock { FontWeight = FontWeights.Medium };
        langTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Language", "Ngôn ngữ", v => { langTitle.Text = v; AutomationProperties.SetName(language, v); });
        var appTitle = new TextBlock { FontWeight = FontWeights.Medium };
        appTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Appearance", "Giao diện", v => { appTitle.Text = v; AutomationProperties.SetName(appearance, v); });
        general.Children.Add(UiTheme.SettingsCard(
            ToggleRow("\uE7E8", startup, "Start with Windows", "Mở cùng Windows",
                "Open silently in the system tray at sign-in.",
                "Tự mở ẩn dưới khay hệ thống khi đăng nhập."),
            UiTheme.SettingsRow("\uE774", langTitle, language),
            UiTheme.SettingsRow("\uE793", appTitle, AppearanceField())));

        general.Children.Add(SectionHeading("Android tools", "Công cụ Android"));
        adbStatusPill = CreateAdbPill();
        var adbHeader = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var adbHeaderTitle = new TextBlock { FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        adbHeaderTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("ADB setup", "Thiết lập ADB", v => adbHeaderTitle.Text = v);
        adbHeader.Children.Add(adbHeaderTitle);
        adbHeader.Children.Add(adbStatusPill);

        var tools = new StackPanel { Margin = new Thickness(0, 10, 0, 2) };
        tools.Children.Add(Field("ADB executable", "Đường dẫn ADB", adb));
        var toolsHelp = Caption("Download Platform Tools from Google, then select the ZIP to install automatically.",
            "Tải Platform Tools từ Google rồi chọn tệp ZIP để tự cài đặt.");
        toolsHelp.Margin = new Thickness(0, 6, 0, 4);
        tools.Children.Add(toolsHelp);
        var toolsActions = new WrapPanel();
        toolsActions.Children.Add(Button("Choose adb.exe…", "Chọn adb.exe…", () =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "ADB|adb.exe", CheckFileExists = true };
            if (dialog.ShowDialog(this) == true) adb.Text = dialog.FileName;
            return Task.CompletedTask;
        }, glyph: "\uE8E5"));
        toolsActions.Children.Add(Button("Download from Google", "Tải từ Google", () =>
        {
            Process.Start(new ProcessStartInfo("https://developer.android.com/tools/releases/platform-tools") { UseShellExecute = true });
            return Task.CompletedTask;
        }, glyph: "\uE896"));
        toolsActions.Children.Add(Button("Install from ZIP…", "Cài từ tệp ZIP…", InstallAdbAsync, glyph: "\uE8F1"));
        tools.Children.Add(toolsActions);

        adbExpander = new Expander { Header = adbHeader, Content = tools, Margin = new Thickness(16, 12, 16, 12) };
        general.Children.Add(UiTheme.Card(adbExpander, padding: new Thickness(0), margin: new Thickness(0, 0, 0, 10), radius: 8));

        general.Children.Add(SectionHeading("About", "Giới thiệu"));
        var aboutIdentity = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        aboutIdentity.Children.Add(UiArtwork.LoadLogo(36));
        var aboutText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var aboutTitle = new TextBlock { Text = $"DeskAcross {GetVersionText()}", FontSize = 14, FontWeight = FontWeights.SemiBold };
        aboutTitle.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        aboutText.Children.Add(aboutTitle);
        aboutText.Children.Add(Caption("For Windows 11", "Dành cho Windows 11"));
        aboutIdentity.Children.Add(aboutText);
        var updateBtn = Button("Check for updates", "Kiểm tra cập nhật", CheckUpdatesAsync, glyph: "\uE895");
        updateBtn.Margin = new Thickness(0);
        general.Children.Add(UiTheme.SettingsCard(UiTheme.SettingsRow(null, aboutIdentity, updateBtn)));

        SelectPage(0);
    }

    private Border CreateAdbPill()
    {
        adbPillIcon.Margin = new Thickness(0, 0, 6, 0);
        adbPillText.FontSize = 11.5;
        adbPillText.FontWeight = FontWeights.SemiBold;
        adbPillText.VerticalAlignment = VerticalAlignment.Center;
        return new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(9, 3, 9, 3),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { adbPillIcon, adbPillText } }
        };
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
        badgeText.SetResourceReference(TextBlock.ForegroundProperty, "DeskBrandAccent");
        var badge = new Border
        {
            Width = 20,
            Height = 20,
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Child = badgeText
        };
        badge.SetResourceReference(Border.BackgroundProperty, "DeskAccentSubtleBg");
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

    private UIElement SpeedControl(string glyph, string en, string vi, TextBox input, Slider slider)
    {
        var title = new TextBlock { FontWeight = FontWeights.Medium };
        title.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize(en, vi, value =>
        {
            title.Text = value;
            AutomationProperties.SetName(input, value);
            AutomationProperties.SetName(slider, value);
        });

        input.Padding = new Thickness(8, 5, 8, 5);
        input.MinHeight = 30;
        input.VerticalAlignment = VerticalAlignment.Center;
        input.TextAlignment = TextAlignment.Center;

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

        var sliderBox = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        sliderBox.Children.Add(slider);
        var rangeLabels = new DockPanel { Margin = new Thickness(2, 1, 2, 0) };
        var slow = new TextBlock { FontSize = 10.5 };
        slow.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        Localize("Slow", "Chậm", v => slow.Text = v);
        var fast = new TextBlock { FontSize = 10.5 };
        fast.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextSecondary");
        Localize("Fast", "Nhanh", v => fast.Text = v);
        DockPanel.SetDock(fast, Dock.Right);
        rangeLabels.Children.Add(fast);
        rangeLabels.Children.Add(slow);
        sliderBox.Children.Add(rangeLabels);

        var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        controls.Children.Add(sliderBox);
        controls.Children.Add(input);

        var note = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(34, 0, 0, 4), Visibility = Visibility.Collapsed };
        note.SetResourceReference(TextBlock.ForegroundProperty, "DeskErrorFg");
        AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
        validation.Add(input, note);

        var row = UiTheme.SettingsRow(glyph, title, controls);
        return new StackPanel { Children = { row, note } };
    }

    private Border ShortcutGridCard(params (string Glyph, string En, string Vi, string Keys)[] rows)
    {
        var grid = new UniformGrid { Columns = 2, Margin = new Thickness(6) };
        shortcutGrids.Add(grid);
        foreach (var (glyph, en, vi, keys) in rows)
        {
            var cell = new DockPanel { Margin = new Thickness(10, 7, 10, 7) };
            var caps = UiTheme.Keycaps(keys);
            DockPanel.SetDock(caps, Dock.Right);
            cell.Children.Add(caps);

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var icon = UiTheme.Glyph(glyph, 14, "DeskTextSecondary");
            icon.Margin = new Thickness(0, 0, 9, 0);
            var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
            text.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
            Localize(en, vi, v => text.Text = v);
            left.Children.Add(icon);
            left.Children.Add(text);
            cell.Children.Add(left);
            grid.Children.Add(cell);
        }
        return UiTheme.Card(grid, padding: new Thickness(2), margin: new Thickness(0, 0, 0, 10), radius: 8);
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
        ShowSavedToast();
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
        transportLabel.Text = T("Transport", "Đường kết nối");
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
            ? selectedDevice.Description
            : model.SelectedSerial ?? T("No phone connected", "Chưa kết nối điện thoại");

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
            adbPillText.Text = T("Setup needed", "Cần thiết lập");
            adbStatusPill.SetResourceReference(Border.BackgroundProperty, "DeskWarnBg");
            adbPillIcon.SetResourceReference(TextBlock.ForegroundProperty, "DeskWarnFg");
            adbPillText.SetResourceReference(TextBlock.ForegroundProperty, "DeskWarnFg");
        }
        else
        {
            adbPillIcon.Text = "\uE73E";
            adbPillText.Text = T("Ready", "Sẵn sàng");
            adbStatusPill.SetResourceReference(Border.BackgroundProperty, "DeskSuccessBg");
            adbPillIcon.SetResourceReference(TextBlock.ForegroundProperty, "DeskSuccessFg");
            adbPillText.SetResourceReference(TextBlock.ForegroundProperty, "DeskSuccessFg");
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
