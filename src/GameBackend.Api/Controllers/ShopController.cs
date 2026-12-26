using System.ComponentModel.DataAnnotations;
using GameBackend.Api.Auth;
using GameBackend.Api.Data;
using GameBackend.Api.Shop;
using GameBackend.Api.Wallet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Controllers;

public record BuyRequest([Required] Guid? RequestId);

[ApiController]
[Route("api/shop")]
public class ShopController(GameDb db, WalletService wallet) : ControllerBase
{
    [HttpGet]
    public Task<List<ShopItem>> List() => db.ShopItems.OrderBy(i => i.Price).ToListAsync();

    [Authorize]
    [HttpPost("{itemId}/buy")]
    public async Task<IActionResult> Buy(string itemId, BuyRequest request)
    {
        // The game only says which item. The price always comes from the database.
        var item = await db.ShopItems.FindAsync(itemId);
        if (item is null) return NotFound();

        int playerId = User.PlayerId();
        var result = await wallet.ChangeAsync(playerId, -item.Price, $"buy:{item.Id}", request.RequestId!.Value,
            item: new OwnedItem { PlayerId = playerId, ItemId = item.Id });

        return result switch
        {
            WalletResult.Done => NoContent(),
            WalletResult.Refused => Problem(statusCode: 409, title: "Not enough coins"),
            _ => Problem(statusCode: 409, title: "You already own this item")
        };
    }
}
