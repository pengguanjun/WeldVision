using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WeldVision.App.Services;
using WeldVision.App.ViewModels;
using WeldVision.Application.Abstractions;
using WeldVision.Application.Services;
using WeldVision.Infrastructure.Services;

namespace WeldVision.App;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var localizationService = _serviceProvider.GetRequiredService<ILocalizationService>();
        var themeService = _serviceProvider.GetRequiredService<IThemeService>();
        localizationService.ApplyLanguage(ApplicationLanguage.Chinese);
        themeService.ApplyTheme(ApplicationTheme.Light);

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var workingDirectory = global::WeldVision.App.MainWindow.ResolveWorkingDirectory();

        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IThemeService, ThemeService>();

        services.AddSingleton<IWorkpieceDataService, WorkpieceDataService>();
        services.AddSingleton<ISeamDetectionEngine, NativeSeamDetectionEngine>();
        services.AddSingleton<IVisualizationSceneBuilder, VisualizationSceneBuilder>();
        services.AddSingleton<IPathPlanningService, IntegratedRobotPathPlanningService>();
        services.AddSingleton<IPerceptionIntegrationService, PerceptionIntegrationService>();
        services.AddSingleton<IWorkbenchHistoryStore>(_ => new JsonWorkbenchHistoryStore(workingDirectory));
        services.AddSingleton<IWorkbenchExporter, JsonWorkbenchExporter>();
        services.AddSingleton<IVideoGenerationService, PythonVideoGenerationService>();
        services.AddSingleton<IWorkbenchOrchestrator, WorkbenchOrchestrator>();

        services.AddSingleton(provider =>
            new MainWindowViewModel(
                provider.GetRequiredService<IWorkbenchOrchestrator>(),
                provider.GetRequiredService<ILocalizationService>(),
                provider.GetRequiredService<IThemeService>(),
                workingDirectory));

        services.AddSingleton<global::WeldVision.App.MainWindow>();
    }
}
