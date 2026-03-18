using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OpenFX.Application.Services;
using OpenFX.Application.UseCases;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;
using OpenFX.Infrastructure.Repositories;
using OpenFX.Infrastructure.Services;
using OpenFX.Presentation.Wpf.Services;
using OpenFX.Presentation.Wpf.ViewModels;
using OpenFX.Presentation.Wpf.Views;

namespace OpenFX.Presentation.Wpf;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;
    private AppDebugLogger? _logger;

    protected override async void OnStartup(StartupEventArgs e)
    {
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenFX");

        Directory.CreateDirectory(dataDirectory);
        _logger = new AppDebugLogger(Path.Combine(dataDirectory, "openfx.log"));
        _logger.InitializeConsole();
        RegisterGlobalExceptionHandlers();
        _logger.Info("Iniciando OpenFX.");

        base.OnStartup(e);
        DapperTypeHandlers.Register();

        var databasePath = Path.Combine(dataDirectory, "openfx.db");
        var settingsPath = Path.Combine(dataDirectory, "projection-settings.json");
        var themeSettingsPath = Path.Combine(dataDirectory, "theme-settings.json");
        var services = new ServiceCollection();
        ConfigureServices(services, $"Data Source={databasePath}", settingsPath, themeSettingsPath);
        _serviceProvider = services.BuildServiceProvider();

        try
        {
            await _serviceProvider.GetRequiredService<SqliteDatabaseInitializer>().InitializeAsync();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
            _logger.Info("Ventana principal inicializada.");
        }
        catch (Exception exception)
        {
            _logger.Error("Fallo durante el arranque.", exception);
            System.Windows.MessageBox.Show(exception.ToString(), "OpenFX - Error de arranque", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is not null)
        {
            var projectionService = _serviceProvider.GetRequiredService<IProjectionService>();
            await projectionService.CloseProjectionAsync();
            await _serviceProvider.DisposeAsync();
        }

        _logger?.Info($"OpenFX finalizando con codigo {e.ApplicationExitCode}.");
        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            _logger?.Error("Excepcion no controlada en Dispatcher.", args.Exception);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            _logger?.Error("Excepcion no controlada en AppDomain.", args.ExceptionObject as Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _logger?.Error("Excepcion no observada en TaskScheduler.", args.Exception);
            args.SetObserved();
        };
    }

    private static void ConfigureServices(IServiceCollection services, string connectionString, string settingsPath, string themeSettingsPath)
    {
        services.AddSingleton(new SqliteConnectionFactory(connectionString));
        services.AddSingleton<SqliteDatabaseInitializer>();
        services.AddSingleton<IProjectionSettingsService>(_ => new ProjectionSettingsService(settingsPath));
        services.AddSingleton<ThemeSettingsService>(_ => new ThemeSettingsService(themeSettingsPath));

        services.AddSingleton<ISongRepository, SongRepository>();
        services.AddSingleton<IServiceRepository, ServiceRepository>();
        services.AddSingleton<IBibleRepository, BibleRepository>();
        services.AddSingleton<IMediaAssetRepository, MediaAssetRepository>();

        services.AddSingleton<ICacheService, CacheService>();
        services.AddSingleton<IBibleService, BibleService>();
        services.AddSingleton<IBibleImportService, BibleImportService>();
        services.AddSingleton<IMediaService, MediaService>();
        services.AddSingleton<IDisplayMonitorService, DisplayMonitorService>();
        services.AddSingleton<IProjectionService, ProjectionService>();

        services.AddSingleton<LoadServiceUseCase>();
        services.AddSingleton<ProjectItemUseCase>();
        services.AddSingleton<ImportBibleUseCase>();
        services.AddSingleton<SearchVerseUseCase>();

        services.AddSingleton<MainViewModel>();
        services.AddTransient<MainWindow>();
        services.AddTransient<ProjectionWindow>();
    }
}
