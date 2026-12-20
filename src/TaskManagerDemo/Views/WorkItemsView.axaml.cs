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

    private async void OnCreateWorkItemClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkItemListViewModel viewModel)
            return;
        
        if(TopLevel.GetTopLevel(this) is not Window owner)
            return;

        var editor = await viewModel.PrepareCreateAsync();
        if (editor is null)
            return;

        var window = new WorkItemEditorWindow(editor);
        var workItemId = await window.ShowDialog<long?>(owner);

        if (workItemId is long id)
            await viewModel.OnWorkItemCreatedAsync(id);
    }
}