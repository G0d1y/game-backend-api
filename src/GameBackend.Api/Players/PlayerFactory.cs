using GameBackend.Api.Data;
using GameBackend.Api.Wallet;

namespace GameBackend.Api.Players;

public class PlayerFactory(GameDb db, IConfiguration config)
{
    // The gift is also a ledger line, so the ledger adds up from the first day.
    public void AddWithGift(Player player)
    {
        player.Coins = config.GetValue<int>("Coins:SignupGift");
        db.CoinTransactions.Add(new CoinTransaction
        {
            Player = player, Amount = player.Coins, Reason = "signup-gift", RequestId = Guid.NewGuid()
        });
    }
}
