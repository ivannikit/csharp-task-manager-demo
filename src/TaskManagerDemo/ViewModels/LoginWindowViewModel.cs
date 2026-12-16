using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;
using TaskManagerDemo.Commands;

namespace TaskManagerDemo.ViewModels;

public sealed class LoginWindowViewModel : INotifyPropertyChanged
{
    private readonly AuthenticationService _authenticationService;
    
    private string _login = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<Account>? LoginSucceeded;
    
    public ICommand LoginCommand { get; }
    
    public LoginWindowViewModel(AuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
        LoginCommand = new AsyncRelayCommand(AttemptLoginAsync);
    }

    public string Login
    {
        get => _login;
        set
        {
            if (_login == value)
                return;

            _login = value;
            OnPropertyChanged();
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (_password == value)
                return;

            _password = value;
            OnPropertyChanged();
        }
    }
    
    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value)
                return;

            _errorMessage = value;
            OnPropertyChanged();
        }
    }
    
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value)
                return;

            _isBusy = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
    private async Task AttemptLoginAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var account = await _authenticationService.AuthenticateAsync(Login, Password);

            if (account is not null)
            {
                LoginSucceeded?.Invoke(account);
                return;
            }

            Password = string.Empty;
            ErrorMessage = "Неверный логин или пароль";
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось выполнить вход. Попробуйте ещё раз.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}