using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Requests;
using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Services;
using InventoryHold.Server.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace InventoryHold.UnitTests.Controllers;

public class HoldsControllerTests
{
    private readonly Mock<IHoldService> _holdService = new();
    private readonly HoldsController _sut;

    public HoldsControllerTests()
    {
        _sut = new HoldsController(_holdService.Object);
    }

    private static HoldResponse SampleHold(string holdId = "H1", HoldStatus status = HoldStatus.Active) =>
        new(holdId, "PROD-001", 3, status, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(15), null, "C1", "O1");

    [Fact]
    public async Task CreateHold_Success_Returns201WithHold()
    {
        var hold = SampleHold();
        _holdService.Setup(s => s.CreateHoldAsync(It.IsAny<CreateHoldRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateHoldResult.Success(hold));

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 3 };
        var result = await _sut.CreateHold(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(hold, created.Value);
    }

    [Fact]
    public async Task CreateHold_ProductNotFound_Returns404()
    {
        _holdService.Setup(s => s.CreateHoldAsync(It.IsAny<CreateHoldRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateHoldResult.ProductNotFound("MISSING"));

        var request = new CreateHoldRequest { ProductId = "MISSING", Quantity = 1 };
        var result = await _sut.CreateHold(request, CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(notFound.Value);
        Assert.Equal("ProductNotFound", error.Code);
    }

    [Fact]
    public async Task CreateHold_InsufficientStock_Returns409()
    {
        _holdService.Setup(s => s.CreateHoldAsync(It.IsAny<CreateHoldRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateHoldResult.InsufficientStock("PROD-001", 100, 5));

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 100 };
        var result = await _sut.CreateHold(request, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(conflict.Value);
        Assert.Equal("InsufficientStock", error.Code);
    }

    [Fact]
    public async Task GetHold_Found_Returns200()
    {
        var hold = SampleHold();
        _holdService.Setup(s => s.GetHoldAsync("H1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetHoldResult.Found(hold, IsExpired: false));

        var result = await _sut.GetHold("H1", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(hold, ok.Value);
    }

    [Fact]
    public async Task GetHold_Expired_Returns410Gone()
    {
        var hold = SampleHold();
        _holdService.Setup(s => s.GetHoldAsync("H1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetHoldResult.Found(hold, IsExpired: true));

        var result = await _sut.GetHold("H1", CancellationToken.None);

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(410, status.StatusCode);
    }

    [Fact]
    public async Task GetHold_NotFound_Returns404()
    {
        _holdService.Setup(s => s.GetHoldAsync("NOPE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetHoldResult.NotFound("NOPE"));

        var result = await _sut.GetHold("NOPE", CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(notFound.Value);
        Assert.Equal("HoldNotFound", error.Code);
    }

    [Fact]
    public async Task ReleaseHold_Success_Returns200()
    {
        var hold = SampleHold(status: HoldStatus.Released);
        _holdService.Setup(s => s.ReleaseHoldAsync("H1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReleaseHoldResult.Success(hold));

        var result = await _sut.ReleaseHold("H1", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(hold, ok.Value);
    }

    [Fact]
    public async Task ReleaseHold_NotFound_Returns404()
    {
        _holdService.Setup(s => s.ReleaseHoldAsync("GONE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReleaseHoldResult.HoldNotFound("GONE"));

        var result = await _sut.ReleaseHold("GONE", CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(notFound.Value);
        Assert.Equal("HoldNotFound", error.Code);
    }

    [Fact]
    public async Task ReleaseHold_AlreadyReleased_Returns409()
    {
        _holdService.Setup(s => s.ReleaseHoldAsync("H1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReleaseHoldResult.AlreadyReleased("H1"));

        var result = await _sut.ReleaseHold("H1", CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(conflict.Value);
        Assert.Equal("AlreadyReleased", error.Code);
    }
}
