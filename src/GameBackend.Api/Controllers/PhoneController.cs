using System.ComponentModel.DataAnnotations;
using GameBackend.Api.Auth;
using GameBackend.Api.Data;
using GameBackend.Api.Players;
using GameBackend.Api.Sms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Controllers;

public record PhoneRequest([Required, RegularExpression("^09[0-9]{9}$")] string Phone);

public record PhoneCodeRequest(
    [Required, RegularExpression("^09[0-9]{9}$")] string Phone,
    [Required, RegularExpression("^[0-9]{6}$")] string Code);

[ApiController]
[LoginMethod("Sms")]
[EnableRateLimiting("login")]
public class PhoneController(GameDb db, PhoneCodeService codes, PlayerFactory players, TokenService tokens) : ControllerBase
{
    [HttpPost("api/auth/phone/code")]
    public async Task<IActionResult> SendCode(PhoneRequest request) =>
        await codes.SendAsync(request.Phone) ? NoContent() : Problem(statusCode: 429, title: "Wait a minute before asking for a new code");

    // Logs in the owner of this phone, or creates an account for a new one.
    [HttpPost("api/auth/phone/login")]
    public async Task<ActionResult<TokenResponse>> Login(PhoneCodeRequest request)
    {
        if (!await codes.UseAsync(request.Phone, request.Code)) return WrongCode();

        var player = await db.Players.SingleOrDefaultAsync(p => p.Phone == request.Phone);
        if (player is null)
        {
            player = new Player { Username = $"player_{Guid.NewGuid():N}"[..19], Phone = request.Phone };
            players.AddWithGift(player);
            await db.SaveChangesAsync();
        }
        return await tokens.IssueAsync(player);
    }

    // Links a phone to the logged-in account, so both ways of logging in open the same account.
    [Authorize]
    [HttpPost("api/me/phone")]
    public async Task<IActionResult> Link(PhoneCodeRequest request)
    {
        if (!await codes.UseAsync(request.Phone, request.Code)) return WrongCode();

        int id = User.PlayerId();
        try
        {
            var player = await db.Players.SingleAsync(p => p.Id == id);
            player.Phone = request.Phone;
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsDuplicate())
        {
            return Problem(statusCode: 409, title: "This phone belongs to another account");
        }
        return NoContent();
    }

    private ObjectResult WrongCode() => Problem(statusCode: 401, title: "Wrong or expired code");
}
