using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskManagerDemo.Models;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Views;

public partial class AccountEditorWindow : Window
{
    private readonly AccountEditorViewModel _viewModel;

    public AccountEditorWindow(AccountEditorViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;

        _viewModel.Saved += OnSaved;
        Closing += OnClosing;
        Closed += OnClosed;
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close();
    
    private void OnSaved(Account account) => Close(account);
    
    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_viewModel.IsBusy)
            e.Cancel = true;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Saved -= OnSaved;
        Closing -= OnClosing;
        Closed -= OnClosed;
    }
}