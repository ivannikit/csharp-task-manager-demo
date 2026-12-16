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
    }

    private async void OnCreateAccountClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        var editorViewModel = viewModel.AccountList.CreateEditorViewModel();
        var window = new AccountEditorWindow(editorViewModel);

        var account = await window.ShowDialog<Account?>(this);
        if(account is null)
            return;
        
        if (!viewModel.AccountList.LoadCommand.CanExecute(null))
            return;
        
        viewModel.AccountList.LoadCommand.Execute(null);
    }
}