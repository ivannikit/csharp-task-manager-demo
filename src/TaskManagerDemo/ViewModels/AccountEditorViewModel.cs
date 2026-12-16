using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Exceptions;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class AccountEditorViewModel : INotifyPropertyChanged
{
    private readonly Account _currentAccount;
    private readonly AccountService _accountService;
    
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<Account>? Saved;

    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public AccountRole Role { get; set; } = AccountRole.User;
    public AccountRole[] AvailableRoles { get; } = Enum.GetValues<AccountRole>();
    public ICommand SaveCommand { get; }

    public AccountEditorViewModel(
        Account currentAccount,
        AccountService accountService)
    {
        _currentAccount = currentAccount;
        _accountService = accountService;
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }

    public bool IsBusy
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    private async Task SaveAsync()
    {
        ErrorMessage = AccountInputValidator.ValidateLogin(Login)
                       ?? AccountInputValidator.ValidatePassword(Password)
                       ?? string.Empty;

        if (ErrorMessage != string.Empty)
            return;

        Account account;
        IsBusy = true;

        try
        {
            account = await _accountService.CreateAsync(
                _currentAccount,
                Login,
                Password,
                Role);
        }
        catch (LoginAlreadyExistsException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }
        catch (AccessDeniedException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось создать аккаунт. Попробуйте ещё раз.";
            return;
        }
        finally
        {
            IsBusy = false;
        }

        Saved?.Invoke(account);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}