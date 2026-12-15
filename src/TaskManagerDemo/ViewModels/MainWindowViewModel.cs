using System;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.ViewModels;

public sealed class MainWindowViewModel
{
    public Account Account { get; }
    public ICommand LogoutCommand { get; }
    public string Title => "Менеджер задач";

    public event Action? LogoutRequested;
    
    public MainWindowViewModel(Account account)
    {
        Account = account;
        LogoutCommand = new RelayCommand(RequestLogout);
    }
    
    private void RequestLogout()
    {
        LogoutRequested?.Invoke();
    }
}