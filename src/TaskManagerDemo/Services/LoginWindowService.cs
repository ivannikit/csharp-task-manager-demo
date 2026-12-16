using System;
using System.Threading.Tasks;
using TaskManagerDemo.Models;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Services;

public sealed class LoginWindowService
{
    private readonly LoginWindowViewModel _viewModel;

    public LoginWindowService(LoginWindowViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public async Task<Account?> ShowAsync()
    {
        var result = new TaskCompletionSource<Account?>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var window = new Views.LoginWindow { DataContext = _viewModel };
        void OnWindowClosed(object? sender, EventArgs e) => result.TrySetResult(null);
        window.Closed += OnWindowClosed;
        
        void OnLoginSucceeded(Account account)
        {
            if (result.TrySetResult(account))
                window.Close();
        }
        _viewModel.LoginSucceeded += OnLoginSucceeded;

        try
        {
            window.Show();
            return await result.Task;
        }
        finally
        {
            _viewModel.LoginSucceeded -= OnLoginSucceeded;
            window.Closed -= OnWindowClosed;
        }
    }
}