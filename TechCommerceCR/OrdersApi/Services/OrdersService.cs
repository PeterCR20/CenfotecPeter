using System.Collections.Concurrent;
using OrdersApi.Messaging;
using SharedContracts;

namespace OrdersApi.Services;

public sealed class OrdersService(
    RabbitMqPublisher publisher,
    ILogger<OrdersService> logger)
{
    private readonly ConcurrentDictionary<int, OrderResponse> _orders = new();
    private int _sequence = 1000;

    public List<OrderResponse> GetAll() =>
        _orders.Values.OrderBy(order => order.OrderId).ToList();

    public OrderResponse? GetById(int id) =>
        _orders.TryGetValue(id, out var order) ? order : null;

    public async Task<OrderResponse?> CreateAsync(
        OrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = new OrderResponse(
            Interlocked.Increment(ref _sequence),
            request.CustomerId,
            request.ProductId,
            request.Quantity,
            request.UnitPrice,
            request.Quantity * request.UnitPrice,
            "Processed");

        var orderCreated = new OrderCreatedEvent(
            Guid.NewGuid(),
            "OrderCreated",
            order.OrderId,
            order.CustomerId,
            order.Total,
            DateTimeOffset.UtcNow,
            request.CustomerEmail);

        try
        {
            await publisher.PublishAsync(orderCreated, cancellationToken);
        }
        catch (OrderEventPublishingException ex)
        {
            logger.LogError(ex, "No se pudo publicar el evento para la orden {OrderId}", order.OrderId);
            return null;
        }

        _orders.TryAdd(order.OrderId, order);
        logger.LogInformation("Orden {OrderId} procesada", order.OrderId);
        return order;
    }
}
