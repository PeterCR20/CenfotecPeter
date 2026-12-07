using Microsoft.AspNetCore.Mvc;
using OrdersApi.Services;
using SharedContracts;

namespace OrdersApi.Controllers;

[ApiController]
[Route("api/processorders")]
public sealed class ProcessOrdersController(OrdersService service) : ControllerBase
{
    [HttpPost("process")]
    public async Task<IActionResult> Process(
        [FromBody] OrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        if (result is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "No fue posible publicar el evento de la orden." });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, result);
    }

    [HttpGet]
    public ActionResult<List<OrderResponse>> GetAll() => Ok(service.GetAll());

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => service.GetById(id) is { } order
        ? Ok(order)
        : NotFound(new { message = "Orden no encontrada." });
}
