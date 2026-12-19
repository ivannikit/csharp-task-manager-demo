using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Data;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.ViewModels;

public sealed class WorkItemListViewModel : INotifyPropertyChanged
{
    private readonly long _accountId;
    private readonly IWorkItemRepository _repository;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<WorkItemListRow> Items { get; } = new();
    public ICommand LoadCommand { get; }

    public string Message
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
        }
    } = string.Empty;

    public WorkItemListViewModel(long accountId, IWorkItemRepository repository)
    {
        _accountId = accountId;
        _repository = repository;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async Task LoadAsync()
    {
        Message = "Загрузка задач…";
        Items.Clear();
        try
        {
            var items = await _repository.GetVisibleToAsync(_accountId);

            foreach (var item in items)
                Items.Add(new WorkItemListRow(item));

            Message = Items.Count == 0 ? "У вас пока нет доступных задач." : string.Empty;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = "Не удалось загрузить задачи. Попробуйте обновить список.";
        }
    }
}

public sealed record WorkItemListRow
{
    public WorkItem Item { get; }
    
    public WorkItemListRow(WorkItem item)
    {
        Item = item;
    }
    
    public string StatusText => Item.Status switch
    {
        WorkStatus.New => "Новая",
        WorkStatus.InProgress => "В работе",
        WorkStatus.Completed => "Выполнена",
        _ => "Неизвестный статус"
    };
}