using InventoryHold.Domain.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryHold.Server.Controllers;

[ApiController]
[Route("api/inventory")]
[Produces("application/json")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Contracts.Responses.InventoryItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInventory(CancellationToken cancellationToken)
    {
        var items = await _inventoryService.GetInventoryAsync(cancellationToken);
        return Ok(items);
    }
}
