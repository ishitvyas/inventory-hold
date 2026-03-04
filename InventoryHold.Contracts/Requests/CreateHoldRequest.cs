using System.ComponentModel.DataAnnotations;

namespace InventoryHold.Contracts.Requests;

public class CreateHoldRequest
{
    [Required]
    public required string ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }

    /// <summary>
    /// Optional customer or order reference for downstream consumers.
    /// </summary>
    public string? CustomerId { get; init; }

    public string? OrderId { get; init; }

    /// <summary>
    /// Hold expiration in minutes. Default 15 if not specified.
    /// </summary>
    [Range(1, 1440)]
    public int? ExpirationMinutes { get; init; }
}
