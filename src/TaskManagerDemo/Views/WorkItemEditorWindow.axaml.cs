using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Views;

public sealed partial class WorkItemEditorWindow : Window
{
    private readonly WorkItemEditorViewModel _viewModel;

    public WorkItemEditorWindow(WorkItemEditorViewModel viewModel)
    {
        InitializeComponent();
        
        _viewModel = viewModel;
        DataContext = viewModel;

        _viewModel.Saved += OnSaved;
        Closing += OnClosing;
        Closed += OnClosed;
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close();

    private void OnSaved(long workItemId) => Close(workItemId);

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