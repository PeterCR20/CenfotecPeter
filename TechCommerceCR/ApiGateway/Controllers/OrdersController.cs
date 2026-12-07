using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;
using SharedContracts;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(OrdersGatewayService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] OrderRequest request,
        CancellationToken cancellationToken)
    {
        var (status, result) = await service.CreateAsync(request, cancellationToken);
        return StatusCode(status, result);
    }
}
