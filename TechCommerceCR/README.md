# TechCommerce CR

Laboratorio de microservicios con ASP.NET Core 10, comunicación HTTP síncrona y notificaciones asíncronas con RabbitMQ. El estilo sigue el ejemplo de clase `BancoDigitalMicroservicios`: controladores, servicios, contratos compartidos, `IHttpClientFactory` y un `BackgroundService`.

## Proyectos

| Proyecto | Puerto / tipo | Responsabilidad |
|---|---|---|
| `ApiGateway` | `http://localhost:5000` | Recibe órdenes y las reenvía por HTTP a OrdersApi |
| `OrdersApi` | `http://localhost:5005` | Valida y registra órdenes en memoria, publica `OrderCreatedEvent` |
| `SharedContracts` | Biblioteca | DTO de solicitud/respuesta y evento compartidos |
| `NotificationsConsumer` | Worker Service | Consume eventos y solicita el correo HTML |

```mermaid
flowchart LR
    Cliente -->|POST /api/orders| ApiGateway
    ApiGateway -->|HTTP + JSON| OrdersApi
    OrdersApi -->|orders.created| RabbitMQ
    RabbitMQ --> NotificationsConsumer
    NotificationsConsumer -->|POST HTML| EmailApi[API externa de correo]
```

La respuesta HTTP de creación no espera al correo. OrdersApi sí espera la confirmación de publicación de RabbitMQ antes de responder `201 Created`. El envío externo confirma que la API aceptó la solicitud, no que el correo llegó a la bandeja.

## Requisitos

- .NET SDK 10
- Docker con Docker Compose, o una instalación local de RabbitMQ
- Una cuenta de correo propia o autorizada para pruebas con la API externa

## Ejecución local

Desde esta carpeta, inicia RabbitMQ:

```powershell
docker compose up -d
```

RabbitMQ Management queda en `http://localhost:15672` (usuario/clave de desarrollo `guest`/`guest`).

Abre tres terminales en esta carpeta y ejecuta:

```powershell
dotnet run --project OrdersApi
dotnet run --project ApiGateway
dotnet run --project NotificationsConsumer
```

Swagger está habilitado únicamente en desarrollo:

- ApiGateway: `http://localhost:5000/swagger`
- OrdersApi: `http://localhost:5005/swagger`

La API de correo está configurada en `NotificationsConsumer/appsettings.json`. Para cambiarla, usa la configuración `EmailApi:BaseUrl` y `EmailApi:Endpoint` o las variables de entorno `EmailApi__BaseUrl` y `EmailApi__Endpoint`. No se envían correos mientras el Worker no esté ejecutándose y no se debe probar con destinatarios no autorizados.

## Prueba HTTP

Envía el siguiente JSON a `POST http://localhost:5000/api/orders`:

```json
{
  "customerId": 10,
  "customerEmail": "correo-propio-o-autorizado@ejemplo.com",
  "productId": 25,
  "quantity": 3,
  "unitPrice": 25000
}
```

Una creación correcta devuelve `201 Created`, el total `75000` y el estado `Processed`. El contrato de `OrdersApi` también expone:

- `GET http://localhost:5005/api/processorders`
- `GET http://localhost:5005/api/processorders/{id}`
- `POST http://localhost:5005/api/processorders/process` (endpoint interno usado por ApiGateway)

Las órdenes de ejemplo se guardan en memoria y se pierden al reiniciar OrdersApi.

## Errores y mensajes

- Datos inválidos: `400 Bad Request`.
- OrdersApi no disponible: `503 Service Unavailable` desde ApiGateway.
- Timeout de OrdersApi: `504 Gateway Timeout`.
- Error o respuesta inválida de OrdersApi: `502 Bad Gateway`.
- Si RabbitMQ no acepta el evento, OrdersApi devuelve `503`; no devuelve una creación exitosa.
- `orders.created` es durable y los mensajes publicados son persistentes.
- El Worker confirma el evento solo después de que la API de correo devuelve un código HTTP exitoso.
- El Worker sigue el manejo de errores visto en clase: registra el fallo y rechaza el mensaje sin reencolarlo (`requeue: false`). No hay una política de reintentos ni una cola de errores configurada; los fallos deben revisarse en los logs.

La entrega es al menos una vez: un fallo después de que el proveedor acepte el correo pero antes del `ack` puede generar un correo duplicado. La confirmación del mensaje no garantiza exactamente un correo. El registro en memoria y la publicación no forman una transacción; en un sistema real se requiere persistencia y un patrón Transactional Outbox.
