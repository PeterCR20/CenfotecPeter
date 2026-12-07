using System.Net;
using System.Net.Http.Json;
using SharedContracts;

namespace ApiGateway.Services;

public sealed class OrdersGatewayService(
    IHttpClientFactory factory,
    ILogger<OrdersGatewayService> logger)
{
    public async Task<(int Status, object Result)> CreateAsync(
        OrderRequest request,
        CancellationToken cancellationToken)
    {
        var client = factory.CreateClient("OrdersApi");

        try
        {
            using var response = await client.PostAsJsonAsync(
                "api/processorders/process", request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                return (400, new { message = "La orden no cumple las validaciones." });
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("OrdersApi respondió con HTTP {StatusCode}", (int)response.StatusCode);
                return (502, new { message = "OrdersApi no pudo procesar la orden." });
            }

            var result = await response.Content.ReadFromJsonAsync<OrderResponse>(
                cancellationToken: cancellationToken);

            return result is null
                ? (502, new { message = "OrdersApi devolvió una respuesta vacía." })
                : ((int)response.StatusCode, result);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Se agotó el tiempo de espera al comunicarse con OrdersApi");
            return (504, new { message = "OrdersApi tardó demasiado en responder." });
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "No fue posible conectarse con OrdersApi");
            return (503, new { message = "OrdersApi no está disponible." });
        }
        catch (System.Text.Json.JsonException ex)
        {
            logger.LogWarning(ex, "OrdersApi devolvió JSON inválido");
            return (502, new { message = "OrdersApi devolvió una respuesta inválida." });
        }
    }
}
