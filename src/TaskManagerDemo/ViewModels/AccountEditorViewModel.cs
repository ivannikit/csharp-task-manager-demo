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
    private readonly Account? _accountToEdit;
    
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<Account>? Saved;

    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public AccountRole Role { get; set; } = AccountRolePolicy.DefaultRole;
    public AccountRole[] AvailableRoles { get; } = Enum.GetValues<AccountRole>();
    public ICommand SaveCommand { get; }

    public AccountEditorViewModel(
        Account currentAccount,
        AccountService accountService,
        Account? accountToEdit = null)
    {
        _currentAccount = currentAccount;
        _accountService = accountService;
        _accountToEdit = accountToEdit;

        if (accountToEdit is not null)
        {
            Login = accountToEdit.Login;
            Role = accountToEdit.Role;
        }

        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }
    
    public string Title => _accountToEdit is null
        ? "Новый аккаунт"
        : "Редактирование аккаунта";

    public string PasswordLabel => _accountToEdit is null
        ? "Пароль"
        : "Новый пароль (можно оставить пустым)";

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
        var passwordError = _accountToEdit is null || !string.IsNullOrEmpty(Password)
            ? AccountInputValidator.ValidatePassword(Password)
            : null;

        ErrorMessage = AccountInputValidator.ValidateLogin(Login)
                       ?? passwordError
                       ?? string.Empty;

        if (ErrorMessage.Length > 0)
            return;

        Account? account;
        IsBusy = true;

        try
        {
            if (_accountToEdit is null)
            {
                account = await _accountService.CreateAsync(
                    _currentAccount, Login, Password, Role);
            }
            else
            {
                account = await _accountService.UpdateAsync(
                    _currentAccount, _accountToEdit.Id, Login, Password, Role);
            }
        }
        catch (Exception exception) when (
            exception is LoginAlreadyExistsException or AccessDeniedException or LastAdminException)
        {
            ErrorMessage = exception.Message;
            return;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось сохранить аккаунт. Попробуйте ещё раз.";
            return;
        }
        finally
        {
            IsBusy = false;
        }

        if (account is null)
        {
            ErrorMessage = "Этот аккаунт больше не существует.";
            return;
        }

        Saved?.Invoke(account);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}