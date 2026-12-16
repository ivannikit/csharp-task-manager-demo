using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TaskManagerDemo.Views;

public partial class DatabaseErrorWindow : Window
{
    private readonly TaskCompletionSource _closed = new(
        TaskCreationOptions.RunContinuationsAsynchronously);

    public DatabaseErrorWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    public Task ShowAndWaitAsync()
    {
        Show();
        return _closed.Task;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _closed.TrySetResult();
    }
}