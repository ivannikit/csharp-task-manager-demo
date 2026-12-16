using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Startup;

public sealed class ApplicationFlow
{
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly DatabaseInitializer _databaseInitializer;
    private readonly Func<LoginWindowService> _createLoginService;
    private readonly Func<Account, MainWindowViewModel> _createMainViewModel;

    public ApplicationFlow(
        IClassicDesktopStyleApplicationLifetime desktop,
        DatabaseInitializer databaseInitializer,
        Func<LoginWindowService> createLoginService,
        Func<Account, MainWindowViewModel> createMainViewModel)
    {
        _desktop = desktop;
        _databaseInitializer = databaseInitializer;
        _createLoginService = createLoginService;
        _createMainViewModel = createMainViewModel;
    }

    public async Task RunAsync()
    {
        if (await InitializeDatabaseAsync())
            await RunSessionsAsync();

        _desktop.Shutdown();
    }

    private async Task<bool> InitializeDatabaseAsync()
    {
        try
        {
            await _databaseInitializer.InitializeAsync();
            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);

            var errorWindow = new Views.DatabaseErrorWindow();
            await errorWindow.ShowAndWaitAsync();
            return false;
        }
    }

    private async Task RunSessionsAsync()
    {
        while (true)
        {
            var loginService = _createLoginService.Invoke();
            var account = await loginService.ShowAsync();

            if (account is null)
                return;

            bool shouldLogInAgain = await ShowMainWindowAsync(account);

            if (!shouldLogInAgain)
                return;
        }
    }

    private async Task<bool> ShowMainWindowAsync(Account account)
    {
        var viewModel = _createMainViewModel.Invoke(account);
        var window = new Views.MainWindow { DataContext = viewModel };

        var closed = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        bool logoutRequested = false;

        void OnLogoutRequested()
        {
            logoutRequested = true;
            window.Close();
        }

        void OnWindowClosed(object? sender, EventArgs e)
        {
            closed.TrySetResult(logoutRequested);
        }

        viewModel.LogoutRequested += OnLogoutRequested;
        window.Closed += OnWindowClosed;

        try
        {
            _desktop.MainWindow = window;
            window.Show();

            return await closed.Task;
        }
        finally
        {
            viewModel.LogoutRequested -= OnLogoutRequested;
            window.Closed -= OnWindowClosed;
        }
    }
}