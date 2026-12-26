using System.Security.Claims;

namespace GameBackend.Api.Auth;

public static class PlayerClaims
{
    // The id comes from the signed token, never from the game client.
    public static int PlayerId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);
}
