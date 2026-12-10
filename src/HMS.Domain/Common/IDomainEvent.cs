namespace HMS.Domain.Common;

/// <summary>
/// Marker interface for domain events dispatched when entity state changes.
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredOnUtc { get; }
}
