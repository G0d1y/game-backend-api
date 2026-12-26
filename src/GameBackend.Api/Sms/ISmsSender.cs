namespace GameBackend.Api.Sms;

// To send real messages, write one class for your SMS provider and register it in Program.cs.
public interface ISmsSender
{
    Task SendAsync(string phone, string text);
}

// Development only: prints the message in the console instead of sending it.
public class ConsoleSmsSender(ILogger<ConsoleSmsSender> logger) : ISmsSender
{
    public Task SendAsync(string phone, string text)
    {
        logger.LogInformation("SMS to {Phone}: {Text}", phone, text);
        return Task.CompletedTask;
    }
}
