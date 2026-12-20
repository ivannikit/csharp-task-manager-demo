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
    private readonly bool _showAssigneeInList;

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
    
    public WorkItemListRow? SelectedItem
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedItem)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasSelection)));
        }
    }

    public bool HasSelection => SelectedItem is not null;

    public WorkItemListViewModel(Account account, IWorkItemRepository repository)
    {
        _accountId = account.Id;
        _showAssigneeInList = account.Role is AccountRole.Manager or AccountRole.Admin;
        _repository = repository;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
    }

    private async Task LoadAsync()
    {
        Message = "Загрузка задач…";
        SelectedItem = null;
        Items.Clear();
        try
        {
            var items = await _repository.GetVisibleToAsync(_accountId);
            foreach (var item in items)
            {
                var row = WorkItemListRow.FromDetails(item, _showAssigneeInList);
                Items.Add(row);
            }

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
    public string AuthorLogin { get; }
    public string AssigneeLogin { get; }
    
    public bool ShowAssigneeInList { get; }

    public static WorkItemListRow FromDetails(WorkItemDetails details, bool showAssigneeInList) =>
        new(details.Item, details.AuthorLogin, details.AssigneeLogin, showAssigneeInList);

    public WorkItemListRow(
        WorkItem item, 
        string authorLogin, 
        string assigneeLogin, 
        bool showAssigneeInList)
    {
        Item = item;
        AuthorLogin = authorLogin;
        AssigneeLogin = assigneeLogin;
        ShowAssigneeInList = showAssigneeInList;
    }
    
    public DateTime LocalCreatedTime => Item.CreatedTime.ToLocalTime();
    
    public string StatusText => Item.Status switch
    {
        WorkStatus.New => "Новая",
        WorkStatus.InProgress => "В работе",
        WorkStatus.Completed => "Выполнена",
        _ => "Неизвестный статус"
    };
}