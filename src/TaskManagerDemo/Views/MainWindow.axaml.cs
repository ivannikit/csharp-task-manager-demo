using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskManagerDemo.Models;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        Opened += OnOpened;
    }
    
    private void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        if (viewModel.WorkItemList.LoadCommand.CanExecute(null))
            viewModel.WorkItemList.LoadCommand.Execute(null);

        if (viewModel.IsAdmin && viewModel.AccountList.LoadCommand.CanExecute(null))
            viewModel.AccountList.LoadCommand.Execute(null);
    }

    private async void OnCreateAccountClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
            await ShowAccountEditorAsync(viewModel);
    }

    private async void OnEditAccountClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;
        
        if (viewModel.AccountList.IsBusy)
            return;

        if (viewModel.AccountList.SelectedAccount is not Account account)
            return;

        await ShowAccountEditorAsync(viewModel, account);
    }

    private async Task ShowAccountEditorAsync(
        MainWindowViewModel viewModel,
        Account? accountToEdit = null)
    {
        var editorViewModel = viewModel.AccountList.CreateEditorViewModel(accountToEdit);
        var editorWindow = new AccountEditorWindow(editorViewModel);
        var savedAccount = await editorWindow.ShowDialog<Account?>(this);

        if (savedAccount is not null)
            viewModel.OnAccountSaved(savedAccount);
    }
    
    private async void OnDeleteAccountClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;
        
        if (viewModel.AccountList.IsBusy)
            return;

        if (viewModel.AccountList.SelectedAccount is not Account account)
            return;

        var dialog = new ConfirmationWindow(
            title: "Удаление аккаунта",
            message: $"Удалить аккаунт «{account.Login}»?",
            confirmButtonText: "Удалить");

        if (await dialog.ShowDialog<bool?>(this) == true)
            await viewModel.DeleteAccountAsync(account.Id);
    }
}