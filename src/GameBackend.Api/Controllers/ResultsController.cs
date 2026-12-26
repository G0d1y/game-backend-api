using System.ComponentModel.DataAnnotations;
using GameBackend.Api.Auth;
using GameBackend.Api.Wallet;
using Microsoft.AspNetCore.Mvc;

namespace GameBackend.Api.Controllers;

public record MatchResult(
    int PlayerId,
    [Required] Guid? RequestId,
    [Range(0, 1_000_000)] int Coins,
    [Range(0, 1_000_000)] int Points);

// Called by the game server after a match, never by the player's phone.
[ApiController]
[ServerKey]
[Route("api/server/results")]
public class ResultsController(WalletService wallet) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(MatchResult match) =>
        await wallet.ChangeAsync(match.PlayerId, match.Coins, "match", match.RequestId!.Value, match.Points) switch
        {
            WalletResult.Done => NoContent(),
            WalletResult.Refused => NotFound(),
            _ => Problem(statusCode: 409, title: "This requestId was used for a different result")
        };
}
