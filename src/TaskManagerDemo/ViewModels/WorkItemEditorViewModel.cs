using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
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

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<long>? Saved;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public Account? SelectedAssignee { get; set; }
    public IReadOnlyList<Account> Assignees { get; }
    public ICommand SaveCommand { get; }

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
        IReadOnlyList<Account> assignees)
    {
        _account = account;
        _service = service;
        Assignees = assignees;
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

        ErrorMessage = string.Empty;
        IsBusy = true;
        
        long? workItemId;
        try
        {
            workItemId = await _service.CreateAsync(_account, Title, Description, assignee.Id);
        }
        catch (Exception exception)
        {
            Trace.WriteLine(exception);
            ErrorMessage = "Не удалось создать задачу. Попробуйте ещё раз.";
            return;
        }
        finally
        {
            IsBusy = false;
        }

        if (workItemId is not long id)
        {
            ErrorMessage = "Проверьте права на создание задачи и выберите исполнителя с ролью User.";
            return;
        }

        Saved?.Invoke(id);
    }

    private void NotifyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}