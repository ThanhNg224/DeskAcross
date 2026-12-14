using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using DeskAcross.Core;

namespace DeskAcross.Windows;

internal sealed partial class MainWindow
{
    private readonly ComboBox appearance = new() { MinWidth = 144, MinHeight = 32 };
    private readonly Dictionary<TextBox, TextBlock> validation = [];
    private Button connect = null!;
    private string? currentAppearance;

    // Use WPF's own theme dictionaries at window scope. Leave the input overlay alone.
    // WPF follows Windows contrast themes even for explicit light and dark choices.
    private void ApplyAppearance(string mode)
    {
        if (currentAppearance == mode) return;
        var name = mode switch { "light" => "Fluent.Light", "dark" => "Fluent.Dark", _ => "Fluent" };
        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/{name}.xaml")
        };
        var dictionaries = Resources.MergedDictionaries;
        if (currentAppearance is null) dictionaries.Add(dictionary);
        else dictionaries[0] = dictionary;
        currentAppearance = mode;
    }

    private FrameworkElement AppearanceField()
    {
        foreach (var (en, vi) in new[] { ("Use system", "Theo hệ thống"), ("Light", "Sáng"), ("Dark", "Tối") })
        {
            var option = new ComboBoxItem();
            Localize(en, vi, text => option.Content = text);
            appearance.Items.Add(option);
        }
        return Field("Appearance", "Giao diện", appearance, inline: true);
    }

    private Grid BuildShell()
    {
        var root = new Grid { Margin = new Thickness(16, 12, 16, 12) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition());
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(Caption("DeskAcross  /  Experimental", "DeskAcross  /  Thử nghiệm"));
        status.FontSize = 22;
        AutomationProperties.SetAutomationId(status, "SessionStatus");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Polite);
        header.Children.Add(status);
        header.Children.Add(backgroundWifiStatus);
        header.Children.Add(errorDetails);
        root.Children.Add(header);

        Grid.SetRow(tabs, 1);
        root.Children.Add(tabs);
        var footer = new StackPanel();
        var actions = new WrapPanel();
        var apply = Button("Apply & reconnect", "Áp dụng và kết nối lại", ApplyAsync);
        apply.SetResourceReference(StyleProperty, "AccentButtonStyle");
        AutomationProperties.SetAutomationId(apply, "ApplySettings");
        actions.Children.Add(apply);
        var release = Button("Return control to PC", "Trả điều khiển về PC", () =>
        {
            model.ReturnLocal();
            return Task.CompletedTask;
        });
        AutomationProperties.SetAcceleratorKey(release, "Ctrl+Alt+Shift+Esc");
        AutomationProperties.SetAutomationId(release, "ReturnToPC");
        actions.Children.Add(release);
        footer.Children.Add(actions);
        footer.Children.Add(Caption("Release shortcut: Ctrl+Alt+Shift+Esc", "Phím trả điều khiển: Ctrl+Alt+Shift+Esc"));
        footer.Children.Add(Caption("Windows/device acceptance pending", "Chưa nghiệm thu Windows/thiết bị"));
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        return root;
    }

    private static void Announce(TextBlock label, string value)
    {
        if (label.Text == value) return;
        label.Text = value;
        if (value.Length == 0 || !label.IsVisible || !AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(label)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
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
    }

    private string EdgeHint(Edge side) => side switch
    {
        Edge.Left => T("Move past the left edge to control Android.", "Di chuột qua cạnh trái để điều khiển Android."),
        Edge.Top => T("Move past the top edge to control Android.", "Di chuột qua cạnh trên để điều khiển Android."),
        Edge.Bottom => T("Move past the bottom edge to control Android.", "Di chuột qua cạnh dưới để điều khiển Android."),
        _ => T("Move past the right edge to control Android.", "Di chuột qua cạnh phải để điều khiển Android.")
    };

    // Keep the native, keyboard-operable picker. The diagram previews the draft only.
    private FrameworkElement EdgePreview()
    {
        var panel = new StackPanel();
        var map = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 8) };
        for (int i = 0; i < 3; i++)
        {
            map.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            map.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }
        Border Badge(string name)
        {
            var badge = new Border
            {
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(14, 6, 14, 6),
                Margin = new Thickness(4), Child = new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center }
            };
            badge.SetResourceReference(Border.BorderBrushProperty, "AccentTextFillColorPrimaryBrush");
            map.Children.Add(badge);
            return badge;
        }
        var desktop = Badge("PC");
        Grid.SetColumn(desktop, 1);
        Grid.SetRow(desktop, 1);
        var phone = Badge("Android");
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap };
        void Update()
        {
            if (edge.SelectedValue is not Edge side) return;
            Grid.SetColumn(phone, side switch { Edge.Left => 0, Edge.Right => 2, _ => 1 });
            Grid.SetRow(phone, side switch { Edge.Top => 0, Edge.Bottom => 2, _ => 1 });
            hint.Text = EdgeHint(side);
            AutomationProperties.SetHelpText(edge, hint.Text);
        }
        edge.SelectionChanged += (_, _) => Update();
        translate.Add(Update);
        panel.Children.Add(map);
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
        if (generalTab) tabs.SelectedIndex = 3;
        else if (field == pointer || field == scroll) tabs.SelectedIndex = 1;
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
