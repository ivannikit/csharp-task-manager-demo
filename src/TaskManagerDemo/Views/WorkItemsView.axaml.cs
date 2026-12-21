using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskManagerDemo.ViewModels;

namespace TaskManagerDemo.Views;

public sealed partial class WorkItemsView : UserControl
{
    public WorkItemsView()
    {
        InitializeComponent();
    }

    private async void OnCreateWorkItemClick(object? sender, RoutedEventArgs e) =>
        await ShowWorkItemEditorAsync(isEditing: false);

    private async void OnEditWorkItemClick(object? sender, RoutedEventArgs e) =>
        await ShowWorkItemEditorAsync(isEditing: true);

    private async Task ShowWorkItemEditorAsync(bool isEditing)
    {
        if (DataContext is not WorkItemListViewModel viewModel)
            return;
        
        if (TopLevel.GetTopLevel(this) is not Window owner)
            return;

        var editor = await viewModel.PrepareEditorAsync(isEditing);
        if (editor is null)
            return;

        var window = new WorkItemEditorWindow(editor);
        var workItemId = await window.ShowDialog<long?>(owner);

        if (workItemId is long id)
            await viewModel.OnWorkItemSavedAsync(id);
    }

    private async void OnDeleteWorkItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkItemListViewModel viewModel)
            return;

        if (viewModel.IsBusy)
            return;

        if (!viewModel.CanManageSelectedWorkItem)
            return;

        if (viewModel.SelectedItem is not { } row)
            return;

        if (TopLevel.GetTopLevel(this) is not Window owner)
            return;

        var item = row.Item;
        var dialog = new ConfirmationWindow(
            title: "Удаление задачи",
            message: $"Удалить задачу «{item.Title}»?",
            confirmButtonText: "Удалить");

        if (await dialog.ShowDialog<bool?>(owner) == true)
            await viewModel.DeleteAsync(item.Id);
    }
}