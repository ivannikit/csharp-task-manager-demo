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
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class WorkItemListViewModel : INotifyPropertyChanged
{
    private readonly Account _account;
    private readonly WorkItemService _service;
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
    
    public bool CanCreateWorkItem => WorkItemService.CanCreate(_account);

    public WorkItemListViewModel(
        Account account, 
        IWorkItemRepository repository, 
        WorkItemService workItemService)
    {
        _account = account;
        _repository = repository;
        _service = workItemService;
        _showAssigneeInList = account.Role is AccountRole.Manager or AccountRole.Admin;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveStatusCommand = new AsyncRelayCommand(SaveStatusAsync);
    }

    private Task LoadAsync() =>
        LoadAsync(SelectedItem?.Item.Id, "Не удалось загрузить задачи. Попробуйте обновить список.");

    public Task OnWorkItemCreatedAsync(long workItemId) =>
        LoadAsync(workItemId, "Задача создана. Не удалось обновить список.");

    private async Task LoadAsync(long? selectedId, string errorMessage)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Message = "Загрузка задач…";

        try
        {
            await ReloadItemsAsync(selectedId);
            Message = Items.Count == 0 ? "У вас пока нет доступных задач." : string.Empty;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = errorMessage;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<WorkItemEditorViewModel?> PrepareCreateAsync()
    {
        if (IsBusy || !CanCreateWorkItem)
            return null;

        IsBusy = true;
        Message = "Загрузка исполнителей…";

        try
        {
            var assignees = await _service.GetAssigneesAsync(_account);
            if (assignees.Count == 0)
            {
                Message = "Для создания задачи нужен исполнитель с ролью User.";
                return null;
            }

            Message = string.Empty;
            return new WorkItemEditorViewModel(_account, _service, assignees);
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = "Не удалось загрузить исполнителей. Попробуйте ещё раз.";
            return null;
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
            saved = await _repository.UpdateStatusAsync(_account.Id, row.Item.Id, option.Status);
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
        var items = await _repository.GetVisibleToAsync(_account.Id);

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