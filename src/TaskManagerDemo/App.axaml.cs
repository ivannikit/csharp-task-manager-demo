using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;
using TaskManagerDemo.Data;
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
            services.AddSingleton<AuthenticationService>();
            
            services.AddSingleton<DatabaseConnectionFactory>();
            services.AddSingleton<DatabaseInitializer>();

            var serviceProvider = services.BuildServiceProvider();

            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.Exit += (_, _) => serviceProvider.Dispose();

            desktop.Startup += async (_, _) =>
            {
                while (true)
                {
                    var loginWindowService =
                        serviceProvider.GetRequiredService<LoginWindowService>();

                    Account? account = await loginWindowService.ShowAsync();

                    if (account is null)
                    {
                        desktop.Shutdown();
                        return;
                    }

                    var viewModel = ActivatorUtilities.CreateInstance<MainWindowViewModel>(
                        serviceProvider,
                        account);

                    var mainWindow = new MainWindow { DataContext = viewModel };
                    bool logoutRequested = false;
                    void OnLogoutRequested()
                    {
                        logoutRequested = true;
                        mainWindow.Close();
                    }

                    var mainWindowClosed = new TaskCompletionSource<bool>(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    void OnMainWindowClosed(object? sender, System.EventArgs e)
                    {
                        mainWindowClosed.TrySetResult(logoutRequested);
                    }

                    viewModel.LogoutRequested += OnLogoutRequested;
                    mainWindow.Closed += OnMainWindowClosed;

                    desktop.MainWindow = mainWindow;
                    mainWindow.Show();

                    bool shouldLogInAgain = await mainWindowClosed.Task;

                    viewModel.LogoutRequested -= OnLogoutRequested;
                    mainWindow.Closed -= OnMainWindowClosed;
                    if (!shouldLogInAgain)
                    {
                        desktop.Shutdown();
                        return;
                    }
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
