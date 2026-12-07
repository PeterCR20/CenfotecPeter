using System.Text.Json;
using RabbitMQ.Client;
using SharedContracts;

namespace OrdersApi.Messaging;

public sealed class RabbitMqPublisher(
    IConfiguration configuration,
    ILogger<RabbitMqPublisher> logger)
{
    private const string QueueName = "orders.created";

    public async Task PublishAsync(
        OrderCreatedEvent orderCreated,
        CancellationToken cancellationToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = configuration["RabbitMq:Host"] ?? "localhost",
                UserName = configuration["RabbitMq:User"] ?? "guest",
                Password = configuration["RabbitMq:Password"] ?? "guest"
            };

            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken);

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var body = JsonSerializer.SerializeToUtf8Bytes(
                orderCreated,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json"
            };

            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: QueueName,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            logger.LogInformation(
                "Evento de orden publicado: {EventId}",
                orderCreated.EventId);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new OrderEventPublishingException(ex);
        }
    }
}
