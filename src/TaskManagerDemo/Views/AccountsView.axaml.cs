using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskManagerDemo.Models;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Views;

public sealed partial class AccountsView : UserControl
{
    public AccountsView()
    {
        InitializeComponent();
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
        if (TopLevel.GetTopLevel(this) is not Window ownerWindow)
            return;

        var editorViewModel = viewModel.AccountList.CreateEditorViewModel(accountToEdit);
        var editorWindow = new AccountEditorWindow(editorViewModel);
        var savedAccount = await editorWindow.ShowDialog<Account?>(ownerWindow);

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

        if (TopLevel.GetTopLevel(this) is not Window ownerWindow)
            return;

        var dialog = new ConfirmationWindow(
            title: "Удаление аккаунта",
            message: $"Удалить аккаунт «{account.Login}»?",
            confirmButtonText: "Удалить");

        if (await dialog.ShowDialog<bool?>(ownerWindow) == true)
            await viewModel.DeleteAccountAsync(account.Id);
    }
}