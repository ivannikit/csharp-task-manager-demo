using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using TaskManagerDemo.Commands;
using TaskManagerDemo.Models;
using TaskManagerDemo.Services;

namespace TaskManagerDemo.ViewModels;

public sealed class WorkItemEditorViewModel : INotifyPropertyChanged
{
    private readonly Account _account;
    private readonly WorkItemService _service;
    private readonly WorkItem? _itemToEdit;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<long>? Saved;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public Account? SelectedAssignee { get; set; }
    public IReadOnlyList<Account> Assignees { get; }
    public ICommand SaveCommand { get; }
    
    public bool IsEditing => _itemToEdit is not null;
    public string WindowTitle => IsEditing ? "Редактирование задачи" : "Новая задача";
    public IReadOnlyList<WorkStatusOption> StatusOptions => WorkStatusOption.All;
    public WorkStatusOption? SelectedStatus { get; set; } = new(WorkStatus.New);

    public bool IsBusy
    {
        get;
        private set
        {
            field = value;
            NotifyChanged();
        }
    }

    public string ErrorMessage
    {
        get;
        private set
        {
            field = value;
            NotifyChanged();
        }
    } = string.Empty;

public WorkItemEditorViewModel(
    Account account,
    WorkItemService service,
    IReadOnlyList<Account> assignees,
    WorkItem? itemToEdit = null)
{
    _account = account;
    _service = service;
    _itemToEdit = itemToEdit;
    Assignees = assignees;

    if (itemToEdit is not null)
    {
        Title = itemToEdit.Title;
        Description = itemToEdit.Description;
        SelectedAssignee = assignees.FirstOrDefault(candidate => 
            candidate.Id == itemToEdit.AssigneeId);
        SelectedStatus = WorkStatusOption.FromStatus(itemToEdit.Status);
    }

    SaveCommand = new AsyncRelayCommand(SaveAsync);
}

private async Task SaveAsync()
{
    if (string.IsNullOrWhiteSpace(Title))
    {
        ErrorMessage = "Введите название задачи.";
        return;
    }

    if (SelectedAssignee is not { } assignee)
    {
        ErrorMessage = "Выберите исполнителя.";
        return;
    }

    if (SelectedStatus is not { } statusOption)
    {
        ErrorMessage = "Выберите статус.";
        return;
    }

    ErrorMessage = string.Empty;
    IsBusy = true;
    
    long? savedId;
    try
    {
        if (IsEditing)
        {
            WorkItem item = _itemToEdit!;
            var updated = await _service.UpdateAsync(
                _account, item, Title, Description, statusOption.Status, assignee.Id);
            savedId = updated ? item.Id : null;
        }
        else
        {
            savedId = await _service.CreateAsync(_account, Title, Description, assignee.Id);
        }
    }
    catch (Exception exception)
    {
        Trace.WriteLine(exception);
        ErrorMessage = "Не удалось сохранить задачу. Попробуйте ещё раз.";
        return;
    }
    finally
    {
        IsBusy = false;
    }

    if (savedId is not long id)
    {
        ErrorMessage = IsEditing
            ? "Задача больше недоступна для изменения или нового исполнителя нельзя назначить."
            : "Проверьте права на создание задачи и выберите исполнителя с ролью User.";
        return;
    }

    Saved?.Invoke(id);
}

    private void NotifyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}