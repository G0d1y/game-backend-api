using System.ComponentModel.DataAnnotations;
using GameBackend.Api.Auth;
using GameBackend.Api.Data;
using GameBackend.Api.Players;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Controllers;

public record RegisterRequest(
    [Required, StringLength(20, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required, StringLength(20)] string Username, [Required, StringLength(100)] string Password);

public record RefreshRequest([Required, StringLength(64)] string RefreshToken);

public record PlayerResponse(int Id, string Username, int Coins);

[ApiController]
[Route("api/auth")]
public class AuthController(GameDb db, IPasswordHasher<Player> hasher, TokenService tokens, PlayerFactory players) : ControllerBase
{
    private static readonly Player Nobody = new() { Username = "" };
    private static readonly string NobodyHash = new PasswordHasher<Player>().HashPassword(Nobody, Guid.NewGuid().ToString());

    [HttpPost("register")]
    [LoginMethod("Password")]
    [EnableRateLimiting("register")]
    public async Task<ActionResult<PlayerResponse>> Register(RegisterRequest request)
    {
        var player = new Player { Username = request.Username };
        player.PasswordHash = hasher.HashPassword(player, request.Password);
        players.AddWithGift(player);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsDuplicate())
        {
            return Problem(statusCode: 409, title: "Username is already taken");
        }

        return StatusCode(201, new PlayerResponse(player.Id, player.Username, player.Coins));
    }

    [HttpPost("login")]
    [LoginMethod("Password")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        var player = await db.Players.SingleOrDefaultAsync(p => p.Username == request.Username);

        // An unknown name does the same hashing work, so response time does not reveal which names exist.
        var result = hasher.VerifyHashedPassword(player ?? Nobody, player?.PasswordHash ?? NobodyHash, request.Password);
        if (player is null || result == PasswordVerificationResult.Failed)
            return Problem(statusCode: 401, title: "Wrong username or password");

        return await tokens.IssueAsync(player);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshRequest request)
    {
        var response = await tokens.RefreshAsync(request.RefreshToken);
        return response is null ? Problem(statusCode: 401, title: "Please log in again") : response;
    }
}
