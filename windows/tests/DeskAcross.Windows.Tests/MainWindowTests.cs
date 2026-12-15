using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Xunit;

namespace DeskAcross.Windows.Tests;

public sealed partial class AppModelTests
{
    [Theory]
    [InlineData("system", "en", "Unlock your phone", "Move past the right edge")]
    [InlineData("light", "vi", "Mở khóa điện thoại", "Di chuột qua cạnh phải")]
    [InlineData("dark", "en", "Unlock your phone", "Move past the right edge")]
    public void NativeWindowTracksPermissionAndReleaseWithoutChangingThePhone(
        string mode, string language, string authorize, string connected) => Sta(async () =>
    {
        // Use the test executable as an existing path. Only the fake Runner can receive calls.
        var runner = new Runner { Devices = "A unauthorized" };
        var settings = new Settings { PreferredSerial = "A", Language = language, Appearance = mode, AdbPath = Environment.ProcessPath! };
        await using var model = new AppModel(settings, new Input(), path => new DeskAcross.Core.AdbClient(path, runner),
            _ => new DeskAcross.Core.DeviceSession(new Backend(), options: new() { HeartbeatInterval = TimeSpan.FromMinutes(1) }),
            settings.AdbPath, Dispatcher.CurrentDispatcher, _ => { }, (_, _, serial) => new FakeScreen(serial));
        var window = new MainWindow(model);
        try
        {
            await model.RefreshAsync();
            var shell = Assert.IsType<Grid>(window.Content);
            shell.Measure(new Size(410, 400));
            shell.Arrange(new Rect(0, 0, 410, 400));
            var controls = Descendants(shell).ToArray();
            T Find<T>(string id) where T : FrameworkElement =>
                Assert.Single(controls.OfType<T>(), c => AutomationProperties.GetAutomationId(c) == id);
            var status = Find<TextBlock>("SessionStatus");
            var phone = Find<ComboBox>("AndroidPhone");
            var connect = Find<Button>("ConnectPhone");
            var release = Find<Button>("ReturnToPC");
            Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(status));
            Assert.StartsWith(authorize, AutomationProperties.GetHelpText(phone));
            Assert.False(connect.IsEnabled);
            var showPhone = Find<Button>("ShowPhoneScreen");
            Assert.False(showPhone.IsEnabled);
            Assert.True(release.IsEnabled);
            Assert.Equal("Ctrl+Alt+Shift+Esc", AutomationProperties.GetAcceleratorKey(release));
            Assert.True(release.ActualHeight > 0);
            Assert.IsType<Style>(window.TryFindResource("AccentButtonStyle"));
            runner.Devices = "A device";
            await model.RefreshAsync();
            Assert.True(model.Connected);
            Assert.StartsWith(connected, AutomationProperties.GetHelpText(phone));
            Assert.False(connect.IsEnabled);
            Assert.True(showPhone.IsEnabled);
            await model.OpenPhoneScreenAsync("fake");
            Assert.True(model.PhoneScreenOpen);
            Assert.StartsWith(language == "vi" ? "Đóng cửa sổ" : "Close the phone window", AutomationProperties.GetHelpText(phone));
            Assert.True(release.IsEnabled);
            await model.ClosePhoneScreenAsync();
            Assert.StartsWith(connected, AutomationProperties.GetHelpText(phone));
            var speed = Assert.Single(controls.OfType<TextBox>(), input =>
                AutomationProperties.GetName(input).StartsWith(language == "vi" ? "Tốc độ con trỏ" : "Pointer speed", StringComparison.Ordinal));
            speed.Text = "NaN";
            Find<Button>("ApplySettings").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetHelpText(speed)));
            Assert.True(model.Connected);
            Assert.Null(model.Error);
            speed.Text = "1,2";
            Assert.True(string.IsNullOrEmpty(AutomationProperties.GetHelpText(speed)));
            await model.DisconnectAsync();
            Assert.True(connect.IsEnabled);
            Assert.True(release.IsEnabled);
        }
        finally { window.Close(); }
    });

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var item in Descendants(child)) yield return item;
        }
    }

    [Theory]
    [InlineData("0,1", true)]
    [InlineData("10.0", true)]
    [InlineData("10.1", false)]
    [InlineData("1,0.1", false)]
    [InlineData("NaN", false)]
    [InlineData("Infinity", false)]
    public void SpeedDraftUsesTheSettingsRange(string input, bool accepted) =>
        Assert.Equal(accepted, MainWindow.TrySpeed(input, out _));

    [Fact]
    public void PolishedUiSupportsStageClickSliderSyncNavigationAndLogo() => Sta(async () =>
    {
        var logo = Assert.IsType<Image>(UiArtwork.LoadLogo(32));
        Assert.NotNull(logo.Source);

        var runner = new Runner { Devices = "A device" };
        var settings = new Settings { PreferredSerial = "A", Edge = DeskAcross.Core.Edge.Right, AdbPath = Environment.ProcessPath! };
        await using var model = new AppModel(settings, new Input(), path => new DeskAcross.Core.AdbClient(path, runner),
            _ => new DeskAcross.Core.DeviceSession(new Backend(), options: new() { HeartbeatInterval = TimeSpan.FromMinutes(1) }),
            settings.AdbPath, Dispatcher.CurrentDispatcher, _ => { }, (_, _, serial) => new FakeScreen(serial));
        var window = new MainWindow(model);
        try
        {
            await model.RefreshAsync();
            var shell = Assert.IsType<Grid>(window.Content);
            var controls = Descendants(shell).ToArray();
            T Find<T>(string id) where T : FrameworkElement =>
                Assert.Single(controls.OfType<T>(), c => AutomationProperties.GetAutomationId(c) == id);

            // Navigation switching
            var navControls = Find<Button>("Nav_Controls");
            var navGeneral = Find<Button>("Nav_General");
            navControls.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var edgeSlotLeft = Find<Button>("EdgeSlot_Left");
            edgeSlotLeft.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var edgeCombo = controls.OfType<ComboBox>().First(c => Equals(c.SelectedValue, DeskAcross.Core.Edge.Left));
            Assert.Equal(DeskAcross.Core.Edge.Left, edgeCombo.SelectedValue);

            // Slider <-> TextBox 2-way sync
            var pointerSlider = Find<Slider>("PointerSpeedSlider");
            var pointerBox = Assert.Single(controls.OfType<TextBox>(), input =>
                AutomationProperties.GetName(input).StartsWith("Pointer speed", StringComparison.Ordinal));
            pointerSlider.Value = 3.5;
            Assert.Equal("3.5", pointerBox.Text);
            pointerBox.Text = "2.4";
            Assert.Equal(2.4, pointerSlider.Value, 1);

            navGeneral.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.NotNull(window.TryFindResource("DeskCardBg"));
        }
        finally { window.Close(); }
    });
}
