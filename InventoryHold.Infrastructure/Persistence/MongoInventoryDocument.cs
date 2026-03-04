using MongoDB.Bson.Serialization.Attributes;

namespace InventoryHold.Infrastructure.Persistence;

public class MongoInventoryDocument
{
    [BsonId]
    public string ProductId { get; set; } = null!;

    public string Name { get; set; } = null!;
    public int Quantity { get; set; }
}
