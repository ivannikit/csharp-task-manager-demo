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
}