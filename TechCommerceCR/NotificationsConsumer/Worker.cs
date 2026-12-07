using System.Globalization;
using System.Net.Mail;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SharedContracts;

namespace NotificationsConsumer;

public sealed class Worker(
    IConfiguration config,
    IHttpClientFactory httpClientFactory,
    ILogger<Worker> logger) : BackgroundService
{
    private const string QueueName = "orders.created";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = config["RabbitMq:Host"] ?? "localhost",
                    UserName = config["RabbitMq:User"] ?? "guest",
                    Password = config["RabbitMq:Password"] ?? "guest"
                };

                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, delivery) =>
                {
                    try
                    {
                        var orderCreated = JsonSerializer.Deserialize<OrderCreatedEvent>(
                            delivery.Body.Span,
                            new JsonSerializerOptions(JsonSerializerDefaults.Web));

                        Validate(orderCreated);
                        await SendConfirmationEmailAsync(orderCreated!, stoppingToken);

                        logger.LogInformation(
                            "Correo aceptado por la API para la orden {OrderId}, evento {EventId}",
                            orderCreated!.OrderId,
                            orderCreated.EventId);
                        await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
                    }
                    catch (JsonException ex)
                    {
                        logger.LogError(ex, "Evento inválido; se descarta para evitar reintentos");
                        await channel.BasicRejectAsync(
                            delivery.DeliveryTag,
                            requeue: false,
                            cancellationToken: stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error procesando notificación");
                        await channel.BasicNackAsync(
                            delivery.DeliveryTag,
                            multiple: false,
                            requeue: false,
                            cancellationToken: stoppingToken);
                    }
                };

                await channel.BasicConsumeAsync(
                    QueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                logger.LogInformation("Esperando mensajes de RabbitMQ...");
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "RabbitMQ no disponible; reintentando en 5 segundos");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task SendConfirmationEmailAsync(
        OrderCreatedEvent orderCreated,
        CancellationToken cancellationToken)
    {
        var html = $"""
            <h1>Orden confirmada</h1>
            <p>Su orden #{HtmlEncoder.Default.Encode(orderCreated.OrderId.ToString(CultureInfo.InvariantCulture))} fue procesada.</p>
            <p>Cliente: {HtmlEncoder.Default.Encode(orderCreated.CustomerId.ToString(CultureInfo.InvariantCulture))}</p>
            <p>Total: &#8353;{HtmlEncoder.Default.Encode(orderCreated.Total.ToString("N2", CultureInfo.InvariantCulture))}</p>
            """;

        var emailRequest = new
        {
            email = orderCreated.CustomerEmail,
            title = "Confirmación de compra - TechCommerce CR",
            text = html
        };
        var endpoint = config["EmailApi:Endpoint"]
            ?? throw new InvalidOperationException("Falta EmailApi:Endpoint");
        var client = httpClientFactory.CreateClient("EmailApi");
        using var response = await client.PostAsJsonAsync(endpoint, emailRequest, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"La API de correo respondió HTTP {(int)response.StatusCode}.",
                inner: null,
                statusCode: response.StatusCode);
        }
    }

    private static void Validate(OrderCreatedEvent? orderCreated)
    {
        if (orderCreated is null ||
            orderCreated.EventId == Guid.Empty ||
            orderCreated.EventType != "OrderCreated" ||
            orderCreated.OrderId <= 0 ||
            orderCreated.CustomerId <= 0 ||
            orderCreated.Total <= 0 ||
            string.IsNullOrWhiteSpace(orderCreated.CustomerEmail) ||
            !MailAddress.TryCreate(orderCreated.CustomerEmail, out _))
        {
            throw new JsonException("El evento no cumple el contrato OrderCreatedEvent.");
        }
    }
}
