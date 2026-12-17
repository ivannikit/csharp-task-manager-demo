using System;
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
        
        if(!viewModel.IsAdmin)
            return;

        if (!viewModel.AccountList.LoadCommand.CanExecute(null))
            return;
        
        viewModel.AccountList.LoadCommand.Execute(null);
    }

    private async void OnCreateAccountClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        var editorViewModel = viewModel.AccountList.CreateEditorViewModel();
        var accountEditorWindow = new AccountEditorWindow(editorViewModel);
        var account = await accountEditorWindow.ShowDialog<Account?>(this);
        
        if(account is null)
            return;
        
        if (!viewModel.AccountList.LoadCommand.CanExecute(null))
            return;
        
        viewModel.AccountList.LoadCommand.Execute(null);
    }
}