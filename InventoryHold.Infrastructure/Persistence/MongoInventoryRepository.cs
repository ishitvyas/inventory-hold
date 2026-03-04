using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public class MongoInventoryRepository : IInventoryRepository
{
    private readonly IMongoCollection<MongoInventoryDocument> _collection;

    public MongoInventoryRepository(IMongoDatabase database, IOptions<MongoOptions> options)
    {
        var settings = options.Value;
        _collection = database.GetCollection<MongoInventoryDocument>(settings.InventoryCollectionName ?? "inventory");
    }

    public async Task<InventoryItem?> GetByProductIdAsync(string productId, CancellationToken cancellationToken = default)
    {
        var doc = await _collection.Find(x => x.ProductId == productId).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : ToEntity(doc);
    }

    public async Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await _collection.Find(FilterDefinition<MongoInventoryDocument>.Empty).ToListAsync(cancellationToken);
        return list.Select(ToEntity).ToList();
    }

    public async Task<bool> TryReserveAsync(string productId, int quantity, CancellationToken cancellationToken = default)
    {
        var filter = Builders<MongoInventoryDocument>.Filter.And(
            Builders<MongoInventoryDocument>.Filter.Eq(x => x.ProductId, productId),
            Builders<MongoInventoryDocument>.Filter.Gte(x => x.Quantity, quantity));
        var update = Builders<MongoInventoryDocument>.Update.Inc(x => x.Quantity, -quantity);
        var options = new FindOneAndUpdateOptions<MongoInventoryDocument> { ReturnDocument = ReturnDocument.After };
        var updated = await _collection.FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        return updated != null;
    }

    public async Task RestoreAsync(string productId, int quantity, CancellationToken cancellationToken = default)
    {
        await _collection.UpdateOneAsync(
            x => x.ProductId == productId,
            Builders<MongoInventoryDocument>.Update.Inc(x => x.Quantity, quantity),
            cancellationToken: cancellationToken);
    }

    public async Task EnsureSeedDataAsync(CancellationToken cancellationToken = default)
    {
        var existing = await _collection.CountDocumentsAsync(FilterDefinition<MongoInventoryDocument>.Empty, cancellationToken: cancellationToken);
        if (existing > 0)
            return;

        var seed = new[]
        {
            new MongoInventoryDocument { ProductId = "PROD-001", Name = "Widget A", Quantity = 100 },
            new MongoInventoryDocument { ProductId = "PROD-002", Name = "Widget B", Quantity = 50 },
            new MongoInventoryDocument { ProductId = "PROD-003", Name = "Gadget X", Quantity = 200 },
            new MongoInventoryDocument { ProductId = "PROD-004", Name = "Gadget Y", Quantity = 75 },
            new MongoInventoryDocument { ProductId = "PROD-005", Name = "Component Z", Quantity = 300 }
        };
        await _collection.InsertManyAsync(seed, cancellationToken: cancellationToken);
    }

    private static InventoryItem ToEntity(MongoInventoryDocument doc) =>
        new()
        {
            ProductId = doc.ProductId,
            Name = doc.Name,
            Quantity = doc.Quantity
        };
}
