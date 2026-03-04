namespace InventoryHold.Contracts.Responses;

public record ErrorResponse(string Code, string Message, string? Detail = null);
