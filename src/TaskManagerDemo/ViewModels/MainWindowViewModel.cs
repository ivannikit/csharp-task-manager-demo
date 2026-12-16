using System;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class MainWindowViewModel
{
    public Account CurrentAccount { get; }
    public AccountListViewModel AccountList { get; }
    public ICommand LogoutCommand { get; }
    
    public event Action? LogoutRequested;

    public string Title => "Менеджер задач";
    public bool IsAdmin => CurrentAccount.Role == AccountRole.Admin;
    
    public MainWindowViewModel(Account currentAccount, AccountService accountService)
    {
        CurrentAccount = currentAccount;
        AccountList = new AccountListViewModel(currentAccount, accountService);
        LogoutCommand = new RelayCommand(RequestLogout);
    }

    private void RequestLogout()
    {
        LogoutRequested?.Invoke();
    }
}