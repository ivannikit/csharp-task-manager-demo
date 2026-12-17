using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Exceptions;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class AccountListViewModel : INotifyPropertyChanged
{
    private readonly AccountService _accountService;
    private Account _currentAccount;
    private IReadOnlyList<Account> _loadedAccounts = Array.Empty<Account>();

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<Account> Accounts { get; } = new();

    public ICommand LoadCommand { get; }

    public AccountListViewModel(Account currentAccount, AccountService accountService)
    {
        _currentAccount = currentAccount;
        _accountService = accountService;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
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
            OnPropertyChanged(nameof(CanEditSelectedAccount));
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

    public string SearchText
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
            ApplySearch();
        }
    } = string.Empty;
    
    public Account? SelectedAccount
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanEditSelectedAccount));
        }
    }
    
    public bool CanEditSelectedAccount => SelectedAccount is not null && !IsBusy;

    private void ApplySearch()
    {
        Accounts.Clear();
        foreach (var account in _loadedAccounts)
        {
            if (account.Login.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                Accounts.Add(account);
        }
    }

    private async Task LoadAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            await ReloadAccountsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> DeleteAsync(long id)
    {
        if (IsBusy)
            return false;

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var deleted = await _accountService.DeleteAsync(_currentAccount, id);

            if (deleted && id == _currentAccount.Id)
                return true;

            if (!deleted)
                ErrorMessage = "Этот аккаунт уже удалён.";

            await ReloadAccountsAsync();
            return deleted;
        }
        catch (AccessDeniedException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
        catch (LastAdminException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось удалить аккаунт. Попробуйте ещё раз.";
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadAccountsAsync()
    {
        try
        {
            _loadedAccounts = await _accountService.GetAllAsync(_currentAccount);
            ApplySearch();
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось обновить список аккаунтов.";
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
    public AccountEditorViewModel CreateEditorViewModel(Account? accountToEdit = null) =>
        new(_currentAccount, _accountService, accountToEdit);
    
    public void UpdateCurrentAccount(Account account) => _currentAccount = account;
}