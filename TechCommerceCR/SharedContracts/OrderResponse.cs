namespace SharedContracts;

public sealed record OrderResponse(
    int OrderId,
    int CustomerId,
    int ProductId,
    int Quantity,
    decimal UnitPrice,
    decimal Total,
    string Status);
