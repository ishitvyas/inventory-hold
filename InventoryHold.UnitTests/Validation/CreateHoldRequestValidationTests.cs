using System.ComponentModel.DataAnnotations;
using InventoryHold.Contracts.Requests;

namespace InventoryHold.UnitTests.Validation;

public class CreateHoldRequestValidationTests
{
    private static List<ValidationResult> Validate(CreateHoldRequest request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 5 };
        var errors = Validate(request);
        Assert.Empty(errors);
    }

    [Fact]
    public void ZeroQuantity_FailsValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 0 };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains("Quantity"));
    }

    [Fact]
    public void NegativeQuantity_FailsValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = -1 };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains("Quantity"));
    }

    [Fact]
    public void ExpirationMinutes_Zero_FailsValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1, ExpirationMinutes = 0 };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains("ExpirationMinutes"));
    }

    [Fact]
    public void ExpirationMinutes_ExceedsMax_FailsValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1, ExpirationMinutes = 1441 };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains("ExpirationMinutes"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(720)]
    [InlineData(1440)]
    public void ExpirationMinutes_WithinRange_PassesValidation(int minutes)
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1, ExpirationMinutes = minutes };
        var errors = Validate(request);
        Assert.DoesNotContain(errors, e => e.MemberNames.Contains("ExpirationMinutes"));
    }

    [Fact]
    public void ExpirationMinutes_Null_PassesValidation()
    {
        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1, ExpirationMinutes = null };
        var errors = Validate(request);
        Assert.Empty(errors);
    }

    [Fact]
    public void OptionalFields_CanBeNull()
    {
        var request = new CreateHoldRequest
        {
            ProductId = "PROD-001",
            Quantity = 1,
            CustomerId = null,
            OrderId = null,
            ExpirationMinutes = null
        };
        var errors = Validate(request);
        Assert.Empty(errors);
    }
}
