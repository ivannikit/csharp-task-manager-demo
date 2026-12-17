using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TaskManagerDemo.Views;

public partial class ConfirmationWindow : Window
{
    public ConfirmationWindow(string title, string message, string confirmButtonText)
    {
        InitializeComponent();

        Title = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmButtonText;
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    private void OnConfirmClick(object? sender, RoutedEventArgs e) => Close(true);
}