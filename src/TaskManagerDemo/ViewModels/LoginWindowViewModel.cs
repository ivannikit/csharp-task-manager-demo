using System;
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

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<Account>? LoginSucceeded;
    
    public ICommand LoginCommand { get; }
    
    public LoginWindowViewModel(AuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
        LoginCommand = new RelayCommand(AttemptLogin);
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

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
    private void AttemptLogin()
    {
        var account = _authenticationService.Authenticate(Login, Password);
        if (account is not null)
        {
            LoginSucceeded?.Invoke(account);
            return;
        }

        Password = string.Empty;
        ErrorMessage = "Неверный логин или пароль";
    }
}