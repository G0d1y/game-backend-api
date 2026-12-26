namespace GameBackend.Api.Shop;

public class ShopItem
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public int Price { get; set; }
}

public class OwnedItem
{
    public int PlayerId { get; set; }
    public required string ItemId { get; set; }
    public DateTime BoughtAt { get; set; } = DateTime.UtcNow;
}
