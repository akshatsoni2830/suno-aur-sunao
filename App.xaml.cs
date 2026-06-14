using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MultiAudioRouter.Services;
using MultiAudioRouter.ViewModels;

namespace MultiAudioRouter;

/// <summary>
/// Application entry point. Configures dependency injection and creates the main window.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = new MainWindow
        {
            DataContext = _serviceProvider.GetRequiredService<MainViewModel>()
        };

        // Restore window size/position from settings
        var settingsService = _serviceProvider.GetRequiredService<ISettingsService>();
        var settings = settingsService.Load();
        mainWindow.Width = settings.WindowWidth;
        mainWindow.Height = settings.WindowHeight;
        mainWindow.Left = settings.WindowLeft;
        mainWindow.Top = settings.WindowTop;

        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Services (singletons — one instance for the app lifetime)
        services.AddSingleton<IAudioEngine, AudioEngine>();
        services.AddSingleton<IDeviceManager, DeviceManager>();
        services.AddSingleton<IProfileManager, ProfileManager>();
        services.AddSingleton<ISettingsService, SettingsService>();

        // ViewModel
        services.AddSingleton<MainViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
