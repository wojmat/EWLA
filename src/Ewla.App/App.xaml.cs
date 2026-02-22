using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using Ewla.App.Services;
using Ewla.Core.Classification;
using Ewla.Core.Config;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Core.Routing;
using Ewla.Platform.Windows;
using Ewla.Providers.ErrorWhisperer;
using Ewla.Providers.SmartSearch;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Ewla.App;

public partial class App : System.Windows.Application
{
    private NotifyIcon? _trayIcon;
    private ServiceProvider? _services;
    private HotkeyService? _hotkeyService;
    private Window? _hotkeyWindow;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        ConfigureLogging();
        var services = ConfigureServices();
        _services = services.BuildServiceProvider();

        SetupTrayIcon();
        SetupHotkey();

        Log.Information("EWLA started");
    }

    private static void ConfigureLogging()
    {
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EWLA",
            "logs");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDir, "ewla-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();
    }

    private static ServiceCollection ConfigureServices()
    {
        var configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EWLA");

        var services = new ServiceCollection();
        services.AddSingleton(new ConfigService(configDir));
        services.AddSingleton<IClassifier, RuleBasedClassifier>();
        services.AddSingleton<IOcrEngine, WindowsOcrEngine>();
        services.AddSingleton<ErrorWhispererProvider>();
        services.AddSingleton<SmartSearchProvider>();
        services.AddSingleton<IActionRouter>(sp =>
            new DefaultActionRouter(
                sp.GetRequiredService<ErrorWhispererProvider>(),
                sp.GetRequiredService<SmartSearchProvider>()));
        services.AddSingleton<SnipOrchestrator>();
        return services;
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "EWLA",
            ContextMenuStrip = new ContextMenuStrip(),
        };

        _trayIcon.ContextMenuStrip.Items.Add("Snip (Ctrl+Shift+X)", null, (_, _) => TriggerSnip());
        _trayIcon.ContextMenuStrip.Items.Add("Exit", null, (_, _) => ExitApp());
        _trayIcon.DoubleClick += (_, _) => TriggerSnip();
    }

    private void SetupHotkey()
    {
        var configService = _services!.GetRequiredService<ConfigService>();
        var config = configService.Load();

        _hotkeyWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
        };
        _hotkeyWindow.Show();
        _hotkeyWindow.Hide();

        var handle = new System.Windows.Interop.WindowInteropHelper(_hotkeyWindow).Handle;
        _hotkeyService = new HotkeyService();

        if (!_hotkeyService.Register(handle, config.Hotkey))
        {
            Log.Warning(
                "Failed to register hotkey {Hotkey}. It may be in use by another application.",
                config.Hotkey);
            _trayIcon?.ShowBalloonTip(
                3000,
                "EWLA",
                $"Could not register hotkey {config.Hotkey}. It may be in use by another application.",
                ToolTipIcon.Warning);
        }

        _hotkeyService.HotkeyPressed += (_, _) => TriggerSnip();
    }

    private void TriggerSnip()
    {
        var orchestrator = _services?.GetRequiredService<SnipOrchestrator>();
        orchestrator?.StartSnipAsync();
    }

    private void ExitApp()
    {
        _hotkeyService?.Dispose();
        _trayIcon?.Dispose();
        _services?.Dispose();
        Log.CloseAndFlush();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayIcon?.Dispose();
        _services?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
