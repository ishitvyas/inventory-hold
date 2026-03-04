using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryHold.Server.Controllers;

[ApiController]
[Route("api/holds")]
[Produces("application/json")]
public class HoldsController : ControllerBase
{
    private readonly IHoldService _holdService;

    public HoldsController(IHoldService holdService)
    {
        _holdService = holdService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<HoldResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllHolds(CancellationToken cancellationToken)
    {
        var holds = await _holdService.GetAllHoldsAsync(cancellationToken);
        return Ok(holds);
    }

    [HttpPost]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateHold([FromBody] Contracts.Requests.CreateHoldRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest(new ErrorResponse("InvalidRequest", "Request body is required."));

        var result = await _holdService.CreateHoldAsync(request, cancellationToken);

        return result switch
        {
            CreateHoldResult.Success success => CreatedAtAction(nameof(GetHold), new { holdId = success.Hold.HoldId }, success.Hold),
            CreateHoldResult.ProductNotFound product => NotFound(new ErrorResponse("ProductNotFound", $"Product '{product.ProductId}' does not exist.", product.ProductId)),
            CreateHoldResult.InsufficientStock stock => Conflict(new ErrorResponse("InsufficientStock",
                $"Insufficient stock for product '{stock.ProductId}'. Requested: {stock.Requested}, Available: {stock.Available}.",
                $"ProductId: {stock.ProductId}")),
            _ => StatusCode(500, new ErrorResponse("InternalError", "An unexpected error occurred."))
        };
    }

    [HttpGet("{holdId}")]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status410Gone)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHold(string holdId, CancellationToken cancellationToken)
    {
        var result = await _holdService.GetHoldAsync(holdId, cancellationToken);

        return result switch
        {
            GetHoldResult.Found found when found.IsExpired => StatusCode(StatusCodes.Status410Gone, found.Hold),
            GetHoldResult.Found found => Ok(found.Hold),
            GetHoldResult.NotFound _ => NotFound(new ErrorResponse("HoldNotFound", $"Hold '{holdId}' does not exist.", holdId)),
            _ => StatusCode(500, new ErrorResponse("InternalError", "An unexpected error occurred."))
        };
    }

    [HttpDelete("{holdId}")]
    [ProducesResponseType(typeof(HoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReleaseHold(string holdId, CancellationToken cancellationToken)
    {
        var result = await _holdService.ReleaseHoldAsync(holdId, cancellationToken);

        return result switch
        {
            ReleaseHoldResult.Success success => Ok(success.Hold),
            ReleaseHoldResult.HoldNotFound _ => NotFound(new ErrorResponse("HoldNotFound", $"Hold '{holdId}' does not exist.", holdId)),
            ReleaseHoldResult.AlreadyReleased _ => Conflict(new ErrorResponse("AlreadyReleased", $"Hold '{holdId}' has already been released.", holdId)),
            _ => StatusCode(500, new ErrorResponse("InternalError", "An unexpected error occurred."))
        };
    }
}
