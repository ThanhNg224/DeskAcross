using System.ComponentModel;
using System.Diagnostics;

namespace DeskAcross.Windows;

internal interface IPhoneScreen : IDisposable
{
    Task<int> Exit { get; }
    void Activate();
    Task StopAsync();
}

// An explicitly selected, separately installed scrcpy. No shell or download;
// the helper is scoped to the same transport and ADB binary as DeskAcross.
internal sealed class PhoneScreen : IPhoneScreen
{
    private readonly Process process;
    private Task? stop;
    public Task<int> Exit { get; }

    private PhoneScreen(Process process)
    {
        this.process = process;
        Exit = WaitAsync();
    }

    internal static ProcessStartInfo Configuration(string executable, string adb, string serial)
    {
        if (!Path.IsPathFullyQualified(executable) ||
            !string.Equals(Path.GetFileName(executable), "scrcpy.exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Select scrcpy.exe from your trusted scrcpy installation.");
        if (!Path.IsPathFullyQualified(adb) || string.IsNullOrWhiteSpace(serial))
            throw new InvalidOperationException("Select Android tools and connect a phone first.");

        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable)!
        };
        info.Environment["ADB"] = adb;
        foreach (var argument in new[] { "--serial=" + serial, "--max-size=1600", "--max-fps=60",
            "--video-bit-rate=6M", "--no-audio", "--no-clipboard-autosync", "--window-title=DeskAcross" })
            info.ArgumentList.Add(argument);
        return info;
    }

    internal static IPhoneScreen Start(string executable, string adb, string serial)
    {
        // scrcpy ships its own adb. Resolve the host's default before changing working directory.
        if (!Path.IsPathFullyQualified(adb))
        {
            if (!string.Equals(adb, "adb.exe", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(adb, "adb", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use an absolute path to adb.exe.");
            adb = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
                .Select(dir => dir.Trim('"')).Prepend(AppContext.BaseDirectory)
                .Where(Path.IsPathFullyQualified).Select(dir => Path.Combine(dir, "adb.exe"))
                .FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("Select adb.exe in Android tools.");
        }
        return new PhoneScreen(Process.Start(Configuration(executable, adb, serial))
            ?? throw new IOException("Could not open the phone screen."));
    }

    private async Task<int> WaitAsync()
    {
        await process.WaitForExitAsync().ConfigureAwait(false);
        return process.ExitCode;
    }

    public void Activate()
    {
        if (Exit.IsCompleted) return;
        process.Refresh();
        if (process.MainWindowHandle is { } handle && handle != 0)
        {
            Native.ShowWindowAsync(handle, 9); // SW_RESTORE
            Native.SetForegroundWindow(handle);
        }
    }

    public Task StopAsync() => stop ??= StopCoreAsync();

    private async Task StopCoreAsync()
    {
        if (Exit.IsCompleted) return;
        try
        {
            if (process.CloseMainWindow())
            {
                await Task.WhenAny(Exit, Task.Delay(TimeSpan.FromSeconds(2)));
                if (Exit.IsCompleted) return;
            }
            // Never kill the process tree: it can contain the shared ADB server.
            process.Kill(entireProcessTree: false);
        }
        catch (InvalidOperationException) when (Exit.IsCompleted || process.HasExited) { }
        catch (Win32Exception) when (Exit.IsCompleted || process.HasExited) { }
        await Exit.WaitAsync(TimeSpan.FromSeconds(3));
    }

    public void Dispose() => process.Dispose();
}
