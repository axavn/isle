using System.IO;
using System.Threading;
using System.Windows;
using IsleWin.Core;

namespace IsleWin;

public partial class App : Application
{
    Mutex? _mutex;
    System.Windows.Forms.NotifyIcon? _tray;
    IslandWindow? _window;

    public static void Log(object? o)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".isle");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "islewin.log"), $"{DateTime.Now:O} {o}\n");
        }
        catch { }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _mutex = new Mutex(true, "IsleWin.SingleInstance", out var created);
        if (!created) { Shutdown(); return; }
        DispatcherUnhandledException += (_, a) => { Log(a.Exception); a.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => Log(a.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, a) => { Log(a.Exception); a.SetObserved(); };

        _window = new IslandWindow();
        _window.Show();
        MakeTray();
        if (e.Args.Contains("--settings")) ShowSettings();
    }

    void MakeTray()
    {
        using var bmp = new System.Drawing.Bitmap(32, 32);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(System.Drawing.Brushes.Black, 1, 8, 30, 16);
            g.FillEllipse(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0x5D, 0xCA, 0xA5)), 21, 13, 6, 6);
        }
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Show/Hide island", null, (_, _) => { if (_window!.IsVisible) _window.Hide(); else _window.Show(); });
        // his menu bar item's Settings…; what the tray held before (placement, hooks, Pomodoro, sounds, Spotify) is there now
        menu.Items.Add("Settings…", null, (_, _) => ShowSettings());
        menu.Items.Add("Quit", null, (_, _) => Shutdown());
        _tray = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.Icon.FromHandle(bmp.GetHicon()), Text = "Isle", ContextMenuStrip = menu, Visible = true };
        _tray.DoubleClick += (_, _) => ShowSettings();
        // the Web API's problems the user can fix (Premium needed, sign-in expired), as a tray note
        _window!.Media.Web.Problem += m => Dispatcher.BeginInvoke(() => _tray?.ShowBalloonTip(4000, "Isle", m, System.Windows.Forms.ToolTipIcon.Info));
    }

    SettingsWindow? _settings;

    void ShowSettings()
    {
        if (_settings is { IsLoaded: true }) { if (_settings.WindowState == WindowState.Minimized) _settings.WindowState = WindowState.Normal; _settings.Activate(); return; }
        _settings = new SettingsWindow(_window!);
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show();
        _settings.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _window?.Claude.Stop(); } catch (Exception ex) { Log(ex); }
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        try { _mutex?.ReleaseMutex(); } catch { }
        base.OnExit(e);
    }
}
