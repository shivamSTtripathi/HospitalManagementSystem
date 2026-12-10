using HMS.Application.Interfaces;

namespace HMS.Infrastructure.Services.Phase4;

/// <summary>
/// Default no-op queue notifier when running outside the SignalR-enabled Web host.
/// </summary>
public sealed class NullOpdQueueNotifier : IOpdQueueNotifier
{
    public Task NotifyQueueChangedAsync(
        Guid hospitalId,
        Guid branchId,
        Guid doctorId,
        DateOnly queueDate,
        string eventType,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
