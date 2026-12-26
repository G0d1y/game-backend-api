using GameBackend.Api.Players;

namespace GameBackend.Api.Wallet;

// One line of the coin ledger. Lines are only added, never changed or deleted.
public class CoinTransaction
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player? Player { get; set; }
    public int Amount { get; set; }
    public required string Reason { get; set; }
    public Guid RequestId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
