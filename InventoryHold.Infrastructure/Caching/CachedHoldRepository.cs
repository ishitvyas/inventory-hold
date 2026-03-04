using System.Text.Json;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace InventoryHold.Infrastructure.Caching;

public class CachedHoldRepository : IHoldRepository
{
    private const string KeyPrefix = "hold:";
    private static readonly TimeSpan HoldCacheTtl = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IHoldRepository _inner;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachedHoldRepository> _logger;

    public CachedHoldRepository(IHoldRepository inner, IDistributedCache cache, ILogger<CachedHoldRepository> logger)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Hold?> GetByIdAsync(string holdId, CancellationToken cancellationToken = default)
    {
        var key = KeyPrefix + holdId;
        var bytes = await _cache.GetAsync(key, cancellationToken);
        if (bytes != null && bytes.Length > 0)
        {
            var cached = JsonSerializer.Deserialize<HoldCacheDto>(bytes, JsonOptions);
            if (cached != null)
                return cached.ToEntity();
        }

        var hold = await _inner.GetByIdAsync(holdId, cancellationToken);
        if (hold != null)
            await SetCacheAsync(key, HoldCacheDto.FromEntity(hold), cancellationToken);

        return hold;
    }

    public Task<IReadOnlyList<Hold>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _inner.GetAllAsync(cancellationToken);

    public async Task<Hold> CreateAsync(Hold hold, CancellationToken cancellationToken = default)
    {
        var created = await _inner.CreateAsync(hold, cancellationToken);
        await SetCacheAsync(KeyPrefix + hold.HoldId, HoldCacheDto.FromEntity(created), cancellationToken);
        return created;
    }

    public async Task<bool> UpdateStatusAsync(string holdId, Contracts.Enums.HoldStatus status, DateTime? releasedAt = null, CancellationToken cancellationToken = default)
    {
        var result = await _inner.UpdateStatusAsync(holdId, status, releasedAt, cancellationToken);
        if (result)
            await _cache.RemoveAsync(KeyPrefix + holdId, cancellationToken);
        return result;
    }

    private async Task SetCacheAsync(string key, HoldCacheDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var json = JsonSerializer.Serialize(dto, JsonOptions);
            await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = HoldCacheTtl }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache hold {HoldId}", dto.HoldId);
        }
    }
}
