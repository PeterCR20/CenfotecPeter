namespace OrdersApi.Messaging;

public sealed class OrderEventPublishingException(Exception innerException)
    : Exception("No fue posible publicar el evento en RabbitMQ.", innerException);
