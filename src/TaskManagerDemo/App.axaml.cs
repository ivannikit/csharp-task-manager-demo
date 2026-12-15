using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;
using TaskManagerDemo.ViewModels;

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

            services.AddSingleton<MainWindowViewModel>();
            services.AddTransient<LoginWindowViewModel>();
            services.AddTransient<LoginWindowService>();

            var serviceProvider = services.BuildServiceProvider();

            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.Exit += (_, _) => serviceProvider.Dispose();

            desktop.Startup += async (_, _) =>
            {
                var loginWindowService =
                    serviceProvider.GetRequiredService<LoginWindowService>();

                Account? login = await loginWindowService.ShowAsync();
                
                if (login is null)
                {
                    desktop.Shutdown();
                    return;
                }

                var mainWindow = new MainWindow();
                mainWindow.DataContext = serviceProvider.GetRequiredService<MainWindowViewModel>();
                mainWindow.Closed += (_, _) => desktop.Shutdown();
                
                desktop.MainWindow = mainWindow;
                mainWindow.Show();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
