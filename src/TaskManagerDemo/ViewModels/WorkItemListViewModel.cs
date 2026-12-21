using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class WorkItemListViewModel : INotifyPropertyChanged
{
    private readonly Account _account;
    private readonly WorkItemService _service;
    private readonly bool _showAssigneeInList;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<WorkItemListRow> Items { get; } = new();
    
    public IReadOnlyList<WorkStatusOption> StatusOptions => WorkStatusOption.All;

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
            NotifyChanged(nameof(CanManageSelectedWorkItem));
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
    
    public bool CanCreateWorkItem => _account.Role.CanCreateWorkItem();
    
    public bool CanManageSelectedWorkItem =>
        SelectedItem is { } row &&
        _account.Role.CanManageWorkItem(row.Item.AuthorId == _account.Id);

    public WorkItemListViewModel(Account account, WorkItemService workItemService)
    {
        _account = account;
        _service = workItemService;
        _showAssigneeInList = account.Role.IsWorkItemAssigneeVisibleInList();
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveStatusCommand = new AsyncRelayCommand(SaveStatusAsync);
    }

    private Task LoadAsync() =>
        LoadAsync(SelectedItem?.Item.Id, "Не удалось загрузить задачи. Попробуйте обновить список.");

    public Task OnWorkItemSavedAsync(long workItemId) =>
        LoadAsync(workItemId, "Задача сохранена. Не удалось обновить список.");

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

    public async Task<WorkItemEditorViewModel?> PrepareEditorAsync(bool isEditing)
    {
        if (IsBusy || (isEditing ? !CanManageSelectedWorkItem : !CanCreateWorkItem))
            return null;

        var itemToEdit = isEditing ? SelectedItem?.Item : null;
        IsBusy = true;
        Message = "Загрузка исполнителей…";

        try
        {
            var assignees = await _service.GetAssigneesAsync(_account, itemToEdit);
            if (assignees.Count == 0)
            {
                Message = isEditing
                    ? "Текущий исполнитель недоступен. Обновите список задач."
                    : "Для создания задачи нужен исполнитель с ролью User.";
                return null;
            }

            Message = string.Empty;
            return new WorkItemEditorViewModel(_account, _service, assignees, itemToEdit);
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = "Не удалось открыть редактор задачи. Попробуйте ещё раз.";
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task DeleteAsync(long workItemId)
    {
        if (IsBusy)
            return;

        if (!CanManageSelectedWorkItem)
            return;

        if (SelectedItem is not { } row)
            return;

        if (row.Item.Id != workItemId)
            return;

        IsBusy = true;
        Message = "Удаление задачи…";
        
        var deleted = false;
        try
        {
            deleted = await _service.DeleteAsync(_account, row.Item);
            if (!deleted)
            {
                Message = "Задача больше недоступна для удаления. Обновите список.";
                return;
            }

            await ReloadItemsAsync(null);
            Message = Items.Count == 0 ? "У вас пока нет доступных задач." : string.Empty;
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            Message = deleted
                ? "Задача удалена. Не удалось обновить список. Попробуйте обновить его вручную."
                : "Не удалось удалить задачу. Попробуйте ещё раз.";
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
            saved = await _service.UpdateStatusAsync(_account, row.Item.Id, option.Status);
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
        var items = await _service.GetVisibleToAsync(_account);

        SelectedItem = null;
        Items.Clear();

        foreach (var item in items)
            Items.Add(WorkItemListRow.FromDetails(item, _showAssigneeInList));

        SelectedItem = Items.FirstOrDefault(row => row.Item.Id == selectedId);
    }

    private void NotifyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}