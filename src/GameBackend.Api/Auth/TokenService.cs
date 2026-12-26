using System.Security.Cryptography;
using System.Text;
using GameBackend.Api.Data;
using GameBackend.Api.Players;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GameBackend.Api.Auth;

public record TokenResponse(string AccessToken, string RefreshToken);

public class TokenService(GameDb db, SymmetricSecurityKey key)
{
    public const string Issuer = "game-backend";
    private static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);

    public async Task<TokenResponse> IssueAsync(Player player)
    {
        await db.RefreshTokens.Where(t => t.PlayerId == player.Id && t.ExpiresAt < DateTime.UtcNow).ExecuteDeleteAsync();
        string refresh = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.RefreshTokens.Add(new RefreshToken
        {
            PlayerId = player.Id,
            TokenHash = Hash(refresh),
            ExpiresAt = DateTime.UtcNow + RefreshLifetime
        });
        await db.SaveChangesAsync();

        string access = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Issuer,
            Expires = DateTime.UtcNow + AccessLifetime,
            Claims = new Dictionary<string, object> { ["sub"] = player.Id.ToString(), ["name"] = player.Username },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
        return new TokenResponse(access, refresh);
    }

    // Returns null when the token is unknown, expired or already used.
    public async Task<TokenResponse?> RefreshAsync(string refreshToken)
    {
        string hash = Hash(refreshToken);
        var player = await (from token in db.RefreshTokens
                            join p in db.Players on token.PlayerId equals p.Id
                            where token.TokenHash == hash && token.ExpiresAt > DateTime.UtcNow
                            select p).SingleOrDefaultAsync();

        // The delete is atomic: of two simultaneous refreshes, only one removes the row.
        if (player is null || await db.RefreshTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync() == 0)
            return null;

        return await IssueAsync(player);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
