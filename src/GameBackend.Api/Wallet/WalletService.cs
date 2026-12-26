using GameBackend.Api.Data;
using GameBackend.Api.Shop;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Wallet;

public enum WalletResult { Done, Refused, Conflict }

public class WalletService(GameDb db)
{
    // Changes the balance and writes the ledger line together, or does nothing.
    // Sending the same requestId again returns Done without changing anything.
    // Refused: no such player, or not enough coins. Conflict: item already owned, or requestId reused for something else.
    public async Task<WalletResult> ChangeAsync(
        int playerId, int coins, string reason, Guid requestId, int points = 0, OwnedItem? item = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Check and change are one SQL statement, so simultaneous requests cannot spend the same coins twice.
        int changed = await db.Players
            .Where(p => p.Id == playerId && (long)p.Coins + coins >= 0 && (long)p.Coins + coins <= int.MaxValue)
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Coins, p => p.Coins + coins)
                .SetProperty(p => p.Score, p => p.Score + points));

        if (changed == 1)
        {
            db.CoinTransactions.Add(new CoinTransaction { PlayerId = playerId, Amount = coins, Reason = reason, RequestId = requestId });
            if (item is not null) db.OwnedItems.Add(item);
            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return WalletResult.Done;
            }
            catch (DbUpdateException e) when (e.IsDuplicate())
            {
                db.ChangeTracker.Clear();
            }
        }

        await transaction.RollbackAsync();
        bool alreadyDone = await db.CoinTransactions.AnyAsync(t =>
            t.PlayerId == playerId && t.RequestId == requestId && t.Amount == coins && t.Reason == reason);
        return alreadyDone ? WalletResult.Done : changed == 0 ? WalletResult.Refused : WalletResult.Conflict;
    }
}
