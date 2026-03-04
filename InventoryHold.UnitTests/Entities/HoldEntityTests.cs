using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;

namespace InventoryHold.UnitTests.Entities;

public class HoldEntityTests
{
    [Fact]
    public void IsExpired_ActiveHold_PastExpiresAt_ReturnsTrue()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        Assert.True(hold.IsExpired);
    }

    [Fact]
    public void IsExpired_ActiveHold_BeforeExpiresAt_ReturnsFalse()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15)
        };
        Assert.False(hold.IsExpired);
    }

    [Fact]
    public void IsExpired_ReleasedHold_PastExpiresAt_ReturnsFalse()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Released,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
            ReleasedAt = DateTime.UtcNow.AddMinutes(-5)
        };
        Assert.False(hold.IsExpired);
    }

    [Fact]
    public void IsActive_ActiveHold_NotExpired_ReturnsTrue()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15)
        };
        Assert.True(hold.IsActive);
    }

    [Fact]
    public void IsActive_ActiveHold_Expired_ReturnsFalse()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Active,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        Assert.False(hold.IsActive);
    }

    [Fact]
    public void IsActive_ReleasedHold_ReturnsFalse()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Released,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15)
        };
        Assert.False(hold.IsActive);
    }

    [Fact]
    public void IsActive_ExpiredStatusHold_ReturnsFalse()
    {
        var hold = new Hold
        {
            HoldId = "H1", ProductId = "P1", Quantity = 1,
            Status = HoldStatus.Expired,
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        };
        Assert.False(hold.IsActive);
    }
}
