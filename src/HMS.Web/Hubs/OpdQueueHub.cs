using HMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HMS.Web.Hubs;

[Authorize]
public sealed class OpdQueueHub : Hub
{
    private readonly ITenantScopeService _tenantScope;

    public OpdQueueHub(ITenantScopeService tenantScope)
    {
        _tenantScope = tenantScope;
    }

    public async Task JoinHospitalQueueGroup(Guid hospitalId)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "SignalRJoinOpdQueueGroup");
        await Groups.AddToGroupAsync(Context.ConnectionId, BuildGroupName(hospitalId));
    }

    public static string BuildGroupName(Guid hospitalId) => $"opd-queue-{hospitalId:N}";
}

public sealed class SignalROpdQueueNotifier : IOpdQueueNotifier
{
    private readonly IHubContext<OpdQueueHub> _hubContext;

    public SignalROpdQueueNotifier(IHubContext<OpdQueueHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyQueueChangedAsync(
        Guid hospitalId,
        Guid branchId,
        Guid doctorId,
        DateOnly queueDate,
        string eventType,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients
            .Group(OpdQueueHub.BuildGroupName(hospitalId))
            .SendAsync("QueueUpdated", new
            {
                hospitalId,
                branchId,
                doctorId,
                queueDate = queueDate.ToString("yyyy-MM-dd"),
                eventType
            }, cancellationToken);
    }
}
