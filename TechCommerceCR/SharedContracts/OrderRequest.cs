using System.ComponentModel.DataAnnotations;

namespace SharedContracts;

public sealed class OrderRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; init; }

    [Required]
    [EmailAddress]
    public string CustomerEmail { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }

    [Range(0.01, double.MaxValue)]
    public decimal UnitPrice { get; init; }
}
