using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GameBackend.Api.Auth;

// Only the game server knows Server:Key. Without a configured key these endpoints stay closed.
[AttributeUsage(AttributeTargets.Class)]
public class ServerKeyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string? expected = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Server:Key"];
        string sent = context.HttpContext.Request.Headers["X-Server-Key"].ToString();

        if (string.IsNullOrEmpty(expected) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(sent)))
            context.Result = new UnauthorizedResult();
    }
}
