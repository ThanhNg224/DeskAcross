namespace DeskAcross.Windows;

internal sealed partial class MainWindow
{
    private string? scrcpyPath;

    internal async Task ShowPhoneScreenAsync()
    {
        if (!model.PhoneScreenOpen && !File.Exists(scrcpyPath))
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = T("Choose scrcpy.exe from your trusted scrcpy installation",
                    "Chọn scrcpy.exe từ bộ cài scrcpy đáng tin cậy"),
                Filter = "scrcpy.exe|scrcpy.exe", CheckFileExists = true
            };
            var selected = model.SelectedSerial;
            if (picker.ShowDialog(this) != true || model.SelectedSerial != selected) return;
            scrcpyPath = picker.FileName;
        }
        await model.OpenPhoneScreenAsync(scrcpyPath ?? "");
    }

    private FrameworkElement PhoneScreenControls()
    {
        var panel = new StackPanel();
        var actions = new WrapPanel();
        var open = new Button { Margin = new Thickness(0, 8, 8, 0), MinHeight = 36, Padding = new Thickness(14, 6, 14, 6) };
        System.Windows.Automation.AutomationProperties.SetAutomationId(open, "ShowPhoneScreen");
        var close = Button("Close phone screen", "Đóng màn hình điện thoại", model.ClosePhoneScreenAsync);
        open.Click += async (_, _) =>
        {
            try { await ShowPhoneScreenAsync(); }
            catch (Exception e) { model.Report(e); }
        };
        actions.Children.Add(open);
        actions.Children.Add(close);
        panel.Children.Add(actions);
        var hint = Caption("Optional: select scrcpy.exe from a trusted installation. Screen-edge control pauses while the phone window is open.",
            "Tùy chọn: chọn scrcpy.exe từ bộ cài đáng tin cậy. Điều khiển qua cạnh màn hình tạm dừng khi cửa sổ điện thoại mở.");
        panel.Children.Add(hint);
        void Update()
        {
            open.Content = model.PhoneScreenOpen ? T("Show phone screen", "Hiện màn hình điện thoại")
                : T("Open phone screen…", "Mở màn hình điện thoại…");
            open.IsEnabled = model.PhoneScreenOpen || model.Connected;
            close.Visibility = model.PhoneScreenOpen ? Visibility.Visible : Visibility.Collapsed;
            hint.Visibility = model.Connected && !model.PhoneScreenOpen ? Visibility.Visible : Visibility.Collapsed;
        }
        model.Changed += Update;
        Closed += (_, _) => model.Changed -= Update;
        translate.Add(Update);
        Update();
        return panel;
    }
}
