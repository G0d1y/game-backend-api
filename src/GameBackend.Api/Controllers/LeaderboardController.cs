using GameBackend.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Controllers;

public record LeaderboardRow(int Rank, string Username, long Score);

[ApiController]
[Route("api/leaderboard")]
public class LeaderboardController(GameDb db) : ControllerBase
{
    [HttpGet]
    public async Task<List<LeaderboardRow>> Top()
    {
        var top = await db.Players
            .OrderByDescending(p => p.Score).ThenBy(p => p.Id)
            .Take(50)
            .Select(p => new { p.Username, p.Score })
            .ToListAsync();

        // Equal scores share a rank: 1, 1, 3.
        return top.Select(p => new LeaderboardRow(top.FindIndex(o => o.Score == p.Score) + 1, p.Username, p.Score)).ToList();
    }
}
