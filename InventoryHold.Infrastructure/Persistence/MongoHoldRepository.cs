using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public class MongoHoldRepository : IHoldRepository
{
    private readonly IMongoCollection<MongoHoldDocument> _collection;

    public MongoHoldRepository(IMongoDatabase database, IOptions<MongoOptions> options)
    {
        var settings = options.Value;
        _collection = database.GetCollection<MongoHoldDocument>(settings.HoldsCollectionName ?? "holds");
    }

    public async Task<Hold?> GetByIdAsync(string holdId, CancellationToken cancellationToken = default)
    {
        var doc = await _collection.Find(x => x.HoldId == holdId).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : ToEntity(doc);
    }

    public async Task<IReadOnlyList<Hold>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var docs = await _collection.Find(FilterDefinition<MongoHoldDocument>.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return docs.Select(ToEntity).ToList();
    }

    public async Task<Hold> CreateAsync(Hold hold, CancellationToken cancellationToken = default)
    {
        var doc = new MongoHoldDocument
        {
            HoldId = hold.HoldId,
            ProductId = hold.ProductId,
            Quantity = hold.Quantity,
            Status = (int)hold.Status,
            CreatedAt = hold.CreatedAt,
            ExpiresAt = hold.ExpiresAt,
            ReleasedAt = hold.ReleasedAt,
            CustomerId = hold.CustomerId,
            OrderId = hold.OrderId
        };
        await _collection.InsertOneAsync(doc, cancellationToken: cancellationToken);
        return hold;
    }

    public async Task<bool> UpdateStatusAsync(string holdId, HoldStatus status, DateTime? releasedAt = null, CancellationToken cancellationToken = default)
    {
        var update = Builders<MongoHoldDocument>.Update
            .Set(x => x.Status, (int)status);
        if (releasedAt.HasValue)
            update = update.Set(x => x.ReleasedAt, releasedAt.Value);

        var result = await _collection.UpdateOneAsync(
            x => x.HoldId == holdId,
            update,
            cancellationToken: cancellationToken);
        return result.ModifiedCount > 0;
    }

    private static Hold ToEntity(MongoHoldDocument doc) =>
        new()
        {
            HoldId = doc.HoldId,
            ProductId = doc.ProductId,
            Quantity = doc.Quantity,
            Status = (HoldStatus)doc.Status,
            CreatedAt = doc.CreatedAt,
            ExpiresAt = doc.ExpiresAt,
            ReleasedAt = doc.ReleasedAt,
            CustomerId = doc.CustomerId,
            OrderId = doc.OrderId
        };
}
