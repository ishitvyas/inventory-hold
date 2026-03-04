using System.Text.Json;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace InventoryHold.Infrastructure.Caching;

public class CachedInventoryRepository : IInventoryRepository
{
    private const string AllKey = "inventory:all";
    private const string ProductKeyPrefix = "inventory:product:";
    private static readonly TimeSpan InventoryCacheTtl = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IInventoryRepository _inner;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachedInventoryRepository> _logger;

    public CachedInventoryRepository(IInventoryRepository inner, IDistributedCache cache, ILogger<CachedInventoryRepository> logger)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
    }

    public async Task<InventoryItem?> GetByProductIdAsync(string productId, CancellationToken cancellationToken = default)
    {
        var key = ProductKeyPrefix + productId;
        var bytes = await _cache.GetAsync(key, cancellationToken);
        if (bytes != null && bytes.Length > 0)
        {
            var cached = JsonSerializer.Deserialize<InventoryItemCacheDto>(bytes, JsonOptions);
            if (cached != null)
                return cached.ToEntity();
        }

        var item = await _inner.GetByProductIdAsync(productId, cancellationToken);
        if (item != null)
            await SetCacheAsync(key, InventoryItemCacheDto.FromEntity(item), cancellationToken);
        return item;
    }

    public async Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var bytes = await _cache.GetAsync(AllKey, cancellationToken);
        if (bytes != null && bytes.Length > 0)
        {
            var list = JsonSerializer.Deserialize<List<InventoryItemCacheDto>>(bytes, JsonOptions);
            if (list != null)
                return list.ConvertAll(x => x.ToEntity());
        }

        var items = await _inner.GetAllAsync(cancellationToken);
        await SetCacheListAsync(AllKey, items, cancellationToken);
        return items;
    }

    public async Task<bool> TryReserveAsync(string productId, int quantity, CancellationToken cancellationToken = default)
    {
        var result = await _inner.TryReserveAsync(productId, quantity, cancellationToken);
        if (result)
            await InvalidateInventoryCacheAsync(productId, cancellationToken);
        return result;
    }

    public async Task RestoreAsync(string productId, int quantity, CancellationToken cancellationToken = default)
    {
        await _inner.RestoreAsync(productId, quantity, cancellationToken);
        await InvalidateInventoryCacheAsync(productId, cancellationToken);
    }

    public Task EnsureSeedDataAsync(CancellationToken cancellationToken = default) =>
        _inner.EnsureSeedDataAsync(cancellationToken);

    private async Task InvalidateInventoryCacheAsync(string productId, CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RemoveAsync(AllKey, cancellationToken);
            await _cache.RemoveAsync(ProductKeyPrefix + productId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate inventory cache for product {ProductId}", productId);
        }
    }

    private async Task SetCacheAsync(string key, InventoryItemCacheDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var json = JsonSerializer.Serialize(dto, JsonOptions);
            await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = InventoryCacheTtl }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache inventory item {ProductId}", dto.ProductId);
        }
    }

    private async Task SetCacheListAsync(string key, IReadOnlyList<InventoryItem> items, CancellationToken cancellationToken)
    {
        try
        {
            var dtos = items.Select(InventoryItemCacheDto.FromEntity).ToList();
            var json = JsonSerializer.Serialize(dtos, JsonOptions);
            await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = InventoryCacheTtl }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache inventory list");
        }
    }
}
