using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Events;
using InventoryHold.Contracts.Requests;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using Moq;

namespace InventoryHold.UnitTests.Services;

public class HoldServiceTests
{
    private readonly Mock<IHoldRepository> _holdRepo = new();
    private readonly Mock<IInventoryRepository> _inventoryRepo = new();
    private readonly Mock<IHoldEventPublisher> _eventPublisher = new();
    private readonly HoldService _sut;

    public HoldServiceTests()
    {
        _sut = new HoldService(_holdRepo.Object, _inventoryRepo.Object, _eventPublisher.Object);
    }

    [Fact]
    public async Task CreateHold_ProductNotFound_ReturnsProductNotFound()
    {
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("MISSING", It.IsAny<CancellationToken>()))
            .ReturnsAsync((InventoryItem?)null);

        var request = new CreateHoldRequest { ProductId = "MISSING", Quantity = 1 };
        var result = await _sut.CreateHoldAsync(request);

        var notFound = Assert.IsType<CreateHoldResult.ProductNotFound>(result);
        Assert.Equal("MISSING", notFound.ProductId);

        _inventoryRepo.Verify(r => r.TryReserveAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _holdRepo.Verify(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateHold_InsufficientStock_PreCheck_ReturnsInsufficientStock()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 5 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 10 };
        var result = await _sut.CreateHoldAsync(request);

        var insufficient = Assert.IsType<CreateHoldResult.InsufficientStock>(result);
        Assert.Equal("PROD-001", insufficient.ProductId);
        Assert.Equal(10, insufficient.Requested);
        Assert.Equal(5, insufficient.Available);

        _inventoryRepo.Verify(r => r.TryReserveAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateHold_AtomicReserveFails_ReturnsInsufficientStock()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 10 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 5 };
        var result = await _sut.CreateHoldAsync(request);

        Assert.IsType<CreateHoldResult.InsufficientStock>(result);
        _holdRepo.Verify(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateHold_Success_CreatesHoldAndPublishesEvent()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 100 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _holdRepo.Setup(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold h, CancellationToken _) => h);

        var request = new CreateHoldRequest
        {
            ProductId = "PROD-001",
            Quantity = 3,
            CustomerId = "CUST-1",
            OrderId = "ORD-1"
        };

        var result = await _sut.CreateHoldAsync(request);

        var success = Assert.IsType<CreateHoldResult.Success>(result);
        Assert.Equal("PROD-001", success.Hold.ProductId);
        Assert.Equal(3, success.Hold.Quantity);
        Assert.Equal(HoldStatus.Active, success.Hold.Status);
        Assert.Equal("CUST-1", success.Hold.CustomerId);
        Assert.Equal("ORD-1", success.Hold.OrderId);
        Assert.Null(success.Hold.ReleasedAt);

        _holdRepo.Verify(r => r.CreateAsync(It.Is<Hold>(h =>
            h.ProductId == "PROD-001" && h.Quantity == 3 && h.Status == HoldStatus.Active),
            It.IsAny<CancellationToken>()), Times.Once);

        _eventPublisher.Verify(p => p.PublishHoldCreatedAsync(
            It.Is<HoldCreatedEvent>(e => e.ProductId == "PROD-001" && e.Quantity == 3),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateHold_DefaultExpiration_Is15Minutes()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 50 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _holdRepo.Setup(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold h, CancellationToken _) => h);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1 };
        var before = DateTime.UtcNow;
        var result = await _sut.CreateHoldAsync(request);
        var after = DateTime.UtcNow;

        var success = Assert.IsType<CreateHoldResult.Success>(result);
        var expectedMinExpiry = before.AddMinutes(15);
        var expectedMaxExpiry = after.AddMinutes(15);
        Assert.InRange(success.Hold.ExpiresAt, expectedMinExpiry, expectedMaxExpiry);
    }

    [Fact]
    public async Task CreateHold_CustomExpiration_IsRespected()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 50 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _holdRepo.Setup(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold h, CancellationToken _) => h);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 1, ExpirationMinutes = 60 };
        var before = DateTime.UtcNow;
        var result = await _sut.CreateHoldAsync(request);
        var after = DateTime.UtcNow;

        var success = Assert.IsType<CreateHoldResult.Success>(result);
        Assert.InRange(success.Hold.ExpiresAt, before.AddMinutes(60), after.AddMinutes(60));
    }

    [Fact]
    public async Task GetHold_NotFound_ReturnsNotFound()
    {
        _holdRepo.Setup(r => r.GetByIdAsync("NOPE", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold?)null);

        var result = await _sut.GetHoldAsync("NOPE");

        var notFound = Assert.IsType<GetHoldResult.NotFound>(result);
        Assert.Equal("NOPE", notFound.HoldId);
    }

    [Fact]
    public async Task GetHold_ActiveHold_ReturnsFoundNotExpired()
    {
        var hold = new Hold
        {
            HoldId = "H1",
            ProductId = "PROD-001",
            Quantity = 2,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15)
        };
        _holdRepo.Setup(r => r.GetByIdAsync("H1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hold);

        var result = await _sut.GetHoldAsync("H1");

        var found = Assert.IsType<GetHoldResult.Found>(result);
        Assert.False(found.IsExpired);
        Assert.Equal("H1", found.Hold.HoldId);
    }

    [Fact]
    public async Task GetHold_ExpiredHold_ReturnsFoundWithIsExpiredTrue()
    {
        var hold = new Hold
        {
            HoldId = "H2",
            ProductId = "PROD-001",
            Quantity = 2,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        _holdRepo.Setup(r => r.GetByIdAsync("H2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hold);

        var result = await _sut.GetHoldAsync("H2");

        var found = Assert.IsType<GetHoldResult.Found>(result);
        Assert.True(found.IsExpired);
    }

    [Fact]
    public async Task ReleaseHold_NotFound_ReturnsHoldNotFound()
    {
        _holdRepo.Setup(r => r.GetByIdAsync("GONE", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold?)null);

        var result = await _sut.ReleaseHoldAsync("GONE");

        Assert.IsType<ReleaseHoldResult.HoldNotFound>(result);
    }

    [Fact]
    public async Task ReleaseHold_AlreadyReleased_ReturnsAlreadyReleased()
    {
        var hold = new Hold
        {
            HoldId = "H3",
            ProductId = "PROD-001",
            Quantity = 1,
            Status = HoldStatus.Released,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            ReleasedAt = DateTime.UtcNow.AddMinutes(-5)
        };
        _holdRepo.Setup(r => r.GetByIdAsync("H3", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hold);

        var result = await _sut.ReleaseHoldAsync("H3");

        var already = Assert.IsType<ReleaseHoldResult.AlreadyReleased>(result);
        Assert.Equal("H3", already.HoldId);
        _inventoryRepo.Verify(r => r.RestoreAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReleaseHold_ActiveHold_RestoresStockAndPublishesReleasedEvent()
    {
        var hold = new Hold
        {
            HoldId = "H4",
            ProductId = "PROD-002",
            Quantity = 5,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            CustomerId = "C1",
            OrderId = "O1"
        };
        _holdRepo.Setup(r => r.GetByIdAsync("H4", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hold);
        _holdRepo.Setup(r => r.UpdateStatusAsync("H4", HoldStatus.Released, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.ReleaseHoldAsync("H4");

        var success = Assert.IsType<ReleaseHoldResult.Success>(result);
        Assert.Equal(HoldStatus.Released, success.Hold.Status);
        Assert.NotNull(success.Hold.ReleasedAt);

        _inventoryRepo.Verify(r => r.RestoreAsync("PROD-002", 5, It.IsAny<CancellationToken>()), Times.Once);
        _holdRepo.Verify(r => r.UpdateStatusAsync("H4", HoldStatus.Released, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Once);

        _eventPublisher.Verify(p => p.PublishHoldReleasedAsync(
            It.Is<HoldReleasedEvent>(e =>
                e.HoldId == "H4" && e.ProductId == "PROD-002" && e.Quantity == 5 && !e.WasExpired),
            It.IsAny<CancellationToken>()), Times.Once);
        _eventPublisher.Verify(p => p.PublishHoldExpiredAsync(It.IsAny<HoldExpiredEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReleaseHold_ExpiredHold_RestoresStockAndPublishesExpiredEvent()
    {
        var hold = new Hold
        {
            HoldId = "H5",
            ProductId = "PROD-003",
            Quantity = 2,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
            CustomerId = "C2"
        };
        _holdRepo.Setup(r => r.GetByIdAsync("H5", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hold);
        _holdRepo.Setup(r => r.UpdateStatusAsync("H5", HoldStatus.Released, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.ReleaseHoldAsync("H5");

        var success = Assert.IsType<ReleaseHoldResult.Success>(result);

        _inventoryRepo.Verify(r => r.RestoreAsync("PROD-003", 2, It.IsAny<CancellationToken>()), Times.Once);

        _eventPublisher.Verify(p => p.PublishHoldExpiredAsync(
            It.Is<HoldExpiredEvent>(e => e.HoldId == "H5" && e.ProductId == "PROD-003"),
            It.IsAny<CancellationToken>()), Times.Once);
        _eventPublisher.Verify(p => p.PublishHoldReleasedAsync(It.IsAny<HoldReleasedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateHold_ConcurrentDepletion_SecondCallerGetsInsufficientStock()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 10 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var reserveCallCount = 0;
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                return Interlocked.Increment(ref reserveCallCount) == 1;
            });
        _holdRepo.Setup(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold h, CancellationToken _) => h);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 10 };

        var task1 = _sut.CreateHoldAsync(request);
        var task2 = _sut.CreateHoldAsync(request);

        var results = await Task.WhenAll(task1, task2);

        Assert.Single(results, r => r is CreateHoldResult.Success);
        Assert.Single(results, r => r is CreateHoldResult.InsufficientStock);
    }

    [Fact]
    public async Task ReleaseHold_DoubleRelease_SecondCallGetsAlreadyReleased()
    {
        var callCount = 0;
        _holdRepo.Setup(r => r.GetByIdAsync("H6", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var isFirst = Interlocked.Increment(ref callCount) == 1;
                return new Hold
                {
                    HoldId = "H6",
                    ProductId = "PROD-001",
                    Quantity = 1,
                    Status = isFirst ? HoldStatus.Active : HoldStatus.Released,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-5),
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                    ReleasedAt = isFirst ? null : DateTime.UtcNow
                };
            });
        _holdRepo.Setup(r => r.UpdateStatusAsync("H6", HoldStatus.Released, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result1 = await _sut.ReleaseHoldAsync("H6");
        var result2 = await _sut.ReleaseHoldAsync("H6");

        Assert.IsType<ReleaseHoldResult.Success>(result1);
        Assert.IsType<ReleaseHoldResult.AlreadyReleased>(result2);
    }

    [Fact]
    public async Task CreateHold_ExactlyAvailableStock_Succeeds()
    {
        var product = new InventoryItem { ProductId = "PROD-001", Name = "Widget", Quantity = 5 };
        _inventoryRepo.Setup(r => r.GetByProductIdAsync("PROD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _inventoryRepo.Setup(r => r.TryReserveAsync("PROD-001", 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _holdRepo.Setup(r => r.CreateAsync(It.IsAny<Hold>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Hold h, CancellationToken _) => h);

        var request = new CreateHoldRequest { ProductId = "PROD-001", Quantity = 5 };
        var result = await _sut.CreateHoldAsync(request);

        Assert.IsType<CreateHoldResult.Success>(result);
    }
}
