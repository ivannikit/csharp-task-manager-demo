using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using TaskManagerDemo.Startup;

namespace TaskManagerDemo;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();
            services.AddApplicationDependencies();
            var serviceProvider = services.BuildServiceProvider();

            var appFlow = ApplicationFlowFactory.Create(serviceProvider, desktop);

            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.Exit += (_, _) => serviceProvider.Dispose();
            desktop.Startup += async (_, _) => await appFlow.RunAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
