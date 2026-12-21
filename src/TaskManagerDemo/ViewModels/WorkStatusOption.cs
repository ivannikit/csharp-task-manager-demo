using System;
using System.Collections.Generic;
using TaskManagerDemo.Models;

namespace TaskManagerDemo.ViewModels;

public readonly record struct WorkStatusOption(WorkStatus Status)
{
    public static IReadOnlyList<WorkStatusOption> All { get; } =
        Array.AsReadOnly<WorkStatusOption>(
        [
            new(WorkStatus.New),
            new(WorkStatus.InProgress),
            new(WorkStatus.Completed)
        ]);
    
    public string Text => GetText(Status);

    public static WorkStatusOption? FromStatus(WorkStatus? status)
    {
        if (status is null)
            return null;

        if (!Enum.IsDefined(status.Value))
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