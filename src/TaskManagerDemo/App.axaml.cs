using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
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
            var serviceProvider = services.BuildServiceProvider();

            desktop.Exit += (_, _) => serviceProvider.Dispose();
            desktop.MainWindow = new LoginWindow
            {
                DataContext = serviceProvider.GetRequiredService<LoginWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
