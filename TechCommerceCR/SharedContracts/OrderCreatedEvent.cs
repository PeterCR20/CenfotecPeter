namespace SharedContracts;

public sealed record OrderCreatedEvent(
    Guid EventId,
    string EventType,
    int OrderId,
    int CustomerId,
    decimal Total,
    DateTimeOffset CreatedAt,
    string CustomerEmail);
