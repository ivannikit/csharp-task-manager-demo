using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Startup;

public static class DependencyInjection
{
    public static void AddApplicationDependencies(
        this IServiceCollection services)
    {
        services.AddTransient<LoginWindowViewModel>();
        services.AddTransient<LoginWindowService>();
        services.AddSingleton<AuthenticationService>();
        services.AddSingleton<AccountService>();
        services.AddSingleton<WorkItemService>();

        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.AddSingleton<DatabaseConnectionFactory>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<IAccountRepository, AccountRepository>();
        services.AddSingleton<IWorkItemRepository, WorkItemRepository>();
    }
}