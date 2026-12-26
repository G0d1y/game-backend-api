using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GameBackend.Api.Auth;

// Hides an endpoint when its login method is off in the settings (Login:Password, Login:Sms).
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class LoginMethodAttribute(string method) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (!context.HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>($"Login:{method}"))
            context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
