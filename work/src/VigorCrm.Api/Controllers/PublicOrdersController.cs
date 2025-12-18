using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.External;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("public/orders")]
public class PublicOrdersController : ControllerBase
{
    private readonly IExternalOrdersService _orders;

    public PublicOrdersController(IExternalOrdersService orders) => _orders = orders;

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        var created = await _orders.CreateAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id, customerId = created.CustomerId }, created);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid id, [FromQuery] Guid customerId, CancellationToken ct)
    {
        var found = await _orders.GetAsync(id, customerId, ct);
        return found is null ? NotFound() : Ok(found);
    }
}
