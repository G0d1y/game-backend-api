using GameBackend.Api.Auth;
using GameBackend.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Controllers;

public record CoinLine(int Id, int Amount, string Reason, DateTime CreatedAt);

public record RankResponse(int Rank, long Score);

[ApiController]
[Authorize]
[Route("api/me")]
public class MeController(GameDb db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PlayerResponse>> Get()
    {
        var player = await db.Players.FindAsync(User.PlayerId());
        return player is null ? Unauthorized() : new PlayerResponse(player.Id, player.Username, player.Coins);
    }

    // Newest first, 20 per page. For the next page, send the last id you got as "before".
    [HttpGet("coins")]
    public async Task<List<CoinLine>> Coins(int before = int.MaxValue)
    {
        int id = User.PlayerId();
        return await db.CoinTransactions
            .Where(t => t.PlayerId == id && t.Id < before)
            .OrderByDescending(t => t.Id)
            .Take(20)
            // SQL Server forgets that the time is UTC; without the mark, phones would read it as local time.
            .Select(t => new CoinLine(t.Id, t.Amount, t.Reason, DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc)))
            .ToListAsync();
    }

    [HttpGet("items")]
    public async Task<List<string>> Items()
    {
        int id = User.PlayerId();
        return await db.OwnedItems.Where(i => i.PlayerId == id).Select(i => i.ItemId).ToListAsync();
    }

    [HttpGet("rank")]
    public async Task<ActionResult<RankResponse>> Rank()
    {
        var player = await db.Players.FindAsync(User.PlayerId());
        if (player is null) return Unauthorized();
        return new RankResponse(await db.Players.CountAsync(p => p.Score > player.Score) + 1, player.Score);
    }
}
