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
        var openLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var open = new Button
        {
            Margin = new Thickness(0),
            MinHeight = 32,
            Padding = new Thickness(12, 5, 12, 5),
            Content = UiTheme.IconButtonContent("\uE7F4", openLabel, 13.5)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(open, "ShowPhoneScreen");
        var close = Button("Close", "Đóng", model.ClosePhoneScreenAsync, glyph: "\uE711");
        close.Margin = new Thickness(8, 0, 0, 0);
        close.MinHeight = 32;
        open.Click += async (_, _) =>
        {
            try { await ShowPhoneScreenAsync(); }
            catch (Exception e) { model.Report(e); }
        };

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(open);
        actions.Children.Add(close);

        var textStack = new StackPanel();
        var title = new TextBlock { FontWeight = FontWeights.Medium, TextWrapping = TextWrapping.Wrap };
        title.SetResourceReference(TextBlock.ForegroundProperty, "DeskTextPrimary");
        Localize("Mirror phone screen", "Mở màn hình điện thoại", v => title.Text = v);
        var hint = Caption("View and tap your phone in a desktop window.",
            "Xem và thao tác điện thoại trong một cửa sổ trên PC.");
        textStack.Children.Add(title);
        textStack.Children.Add(hint);

        void Update()
        {
            string label = model.PhoneScreenOpen ? T("Show window", "Hiện cửa sổ") : T("Open window…", "Mở cửa sổ…");
            openLabel.Text = label;
            System.Windows.Automation.AutomationProperties.SetName(open, label);
            open.IsEnabled = model.PhoneScreenOpen || model.Connected;
            close.Visibility = model.PhoneScreenOpen ? Visibility.Visible : Visibility.Collapsed;
        }
        model.Changed += Update;
        Closed += (_, _) => model.Changed -= Update;
        translate.Add(Update);
        Update();
        return UiTheme.SettingsRow("\uE7F4", textStack, actions);
    }
}
