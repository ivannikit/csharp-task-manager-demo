using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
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
    
    public IReadOnlyList<WorkStatusOption> StatusOptions { get; } =
    [
        new(WorkStatus.New),
        new(WorkStatus.InProgress),
        new(WorkStatus.Completed)
    ];

    public ICommand LoadCommand { get; }
    public ICommand SaveStatusCommand { get; }

    public string Message
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            NotifyChanged(nameof(Message));
        }
    } = string.Empty;

    public WorkItemListRow? SelectedItem
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            SelectedStatus = WorkStatusOption.FromStatus(value?.Item.Status);
            
            NotifyChanged(nameof(SelectedItem));
            NotifyChanged(nameof(HasSelection));
            NotifyChanged(nameof(CanSaveStatus));
        }
    }

    public WorkStatusOption? SelectedStatus
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            NotifyChanged(nameof(SelectedStatus));
            NotifyChanged(nameof(CanSaveStatus));
        }
    }

    public bool IsBusy
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            NotifyChanged(nameof(IsBusy));
            NotifyChanged(nameof(CanSaveStatus));
        }
    }

    public bool HasSelection => SelectedItem is not null;

    public bool CanSaveStatus =>
        !IsBusy &&
        SelectedItem is { } item &&
        SelectedStatus is { } option &&
        option.Status != item.Item.Status;

    public WorkItemListViewModel(Account account, IWorkItemRepository repository)
    {
        _accountId = account.Id;
        _showAssigneeInList = account.Role is AccountRole.Manager or AccountRole.Admin;
        _repository = repository;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveStatusCommand = new AsyncRelayCommand(SaveStatusAsync);
    }

    private async Task LoadAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Message = "Загрузка задач…";

        try
        {
            await ReloadItemsAsync(SelectedItem?.Item.Id);
            Message = Items.Count == 0 ? "У вас пока нет доступных задач." : string.Empty;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = "Не удалось загрузить задачи. Попробуйте обновить список.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveStatusAsync()
    {
        if (!CanSaveStatus || SelectedItem is not { } row || SelectedStatus is not { } option)
            return;

        IsBusy = true;
        Message = "Сохранение статуса…";
        var saved = false;

        try
        {
            saved = await _repository.UpdateStatusAsync(_accountId, row.Item.Id, option.Status);
            if (!saved)
            {
                Message = "Задача больше недоступна для изменения. Обновите список.";
                return;
            }

            await ReloadItemsAsync(row.Item.Id);
            Message = string.Empty;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = saved
                ? "Статус сохранён. Не удалось перечитать задачи. Обновите список."
                : "Не удалось сохранить статус. Попробуйте ещё раз.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadItemsAsync(long? selectedId)
    {
        var items = await _repository.GetVisibleToAsync(_accountId);

        SelectedItem = null;
        Items.Clear();

        foreach (var item in items)
            Items.Add(WorkItemListRow.FromDetails(item, _showAssigneeInList));

        SelectedItem = Items.FirstOrDefault(row => row.Item.Id == selectedId);
    }

    private void NotifyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
    public string StatusText => WorkStatusOption.GetText(Item.Status);
}

public readonly record struct WorkStatusOption(WorkStatus Status)
{
    public string Text => GetText(Status);

    public static WorkStatusOption? FromStatus(WorkStatus? status)
    {
        if(status is null)
            return null;
        
        if(!Enum.IsDefined(status.Value))
            return null;

        return new WorkStatusOption(status.Value);
    }

    public static string GetText(WorkStatus status) => status switch
    {
        WorkStatus.New => "Новая",
        WorkStatus.InProgress => "В работе",
        WorkStatus.Completed => "Выполнена",
        _ => "Неизвестный статус"
    };
}