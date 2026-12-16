using System;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.DependencyInjection;
using TaskManagerDemo.Data;
using TaskManagerDemo.Services;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Startup;

public static class ApplicationFlowFactory
{
    public static ApplicationFlow Create(
        IServiceProvider serviceProvider,
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        return new ApplicationFlow(
            desktop,
            serviceProvider.GetRequiredService<DatabaseInitializer>(),
            () => serviceProvider.GetRequiredService<LoginWindowService>(),
            account => ActivatorUtilities.CreateInstance<MainWindowViewModel>(
                serviceProvider,
                account));
    }
}