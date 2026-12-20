using System;
using System.Windows.Input;
using System.ComponentModel;
using System.Threading.Tasks;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Models;
using TaskManagerDemo.Data;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    public Account CurrentAccount { get; private set; }
    public AccountListViewModel AccountList { get; }
    public WorkItemListViewModel WorkItemList { get; }
    public ICommand LogoutCommand { get; }
    
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? LogoutRequested;

    public string Title => "Менеджер задач";
    public bool IsAdmin => CurrentAccount.Role == AccountRole.Admin;
    
    public MainWindowViewModel(
        Account currentAccount,
        AccountService accountService,
        IWorkItemRepository workItemRepository,
        WorkItemService workItemService)
    {
        CurrentAccount = currentAccount;
        AccountList = new AccountListViewModel(currentAccount, accountService);
        WorkItemList = new WorkItemListViewModel(currentAccount, workItemRepository, workItemService);
        LogoutCommand = new RelayCommand(RequestLogout);
    }

    private void RequestLogout()
    {
        LogoutRequested?.Invoke();
    }
    
    public void OnAccountSaved(Account account)
    {
        if (account.Id == CurrentAccount.Id)
        {
            if (account.Role != CurrentAccount.Role)
            {
                RequestLogout();
                return;
            }

            CurrentAccount = account;
            AccountList.UpdateCurrentAccount(account);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentAccount)));
        }

        if (AccountList.LoadCommand.CanExecute(null))
            AccountList.LoadCommand.Execute(null);
    }
    
    public async Task DeleteAccountAsync(long id)
    {
        var deleted = await AccountList.DeleteAsync(id);

        if (deleted && id == CurrentAccount.Id)
            RequestLogout();
    }
}