using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GameBackend.Api.Auth;
using GameBackend.Api.Controllers;
using GameBackend.Api.Sms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace GameBackend.Tests;

// Keeps the last code per phone, so a test can "read the message".
public class FakeSms : ISmsSender
{
    public ConcurrentDictionary<string, string> Codes { get; } = new();

    public Task SendAsync(string phone, string text)
    {
        Codes[phone] = text[^6..];
        return Task.CompletedTask;
    }
}

public class PhoneLoginTests : IAsyncLifetime
{
    // A new server per test, because the login limit is shared by all requests of one server.
    private readonly ApiFactory _factory = new();
    private readonly FakeSms _sms = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ISmsSender>(_sms))).CreateClient();
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => ((IAsyncLifetime)_factory).DisposeAsync();

    private Task<HttpResponseMessage> SendCode(string phone) => _client.PostAsJsonAsync("/api/auth/phone/code", new { phone });

    private Task<HttpResponseMessage> Login(string phone, string code) =>
        _client.PostAsJsonAsync("/api/auth/phone/login", new { phone, code });

    private async Task UseTokenOf(HttpResponseMessage login)
    {
        var tokens = await login.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<TokenResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
    }

    private async Task<PlayerResponse> Me() => (await _client.GetFromJsonAsync<PlayerResponse>("/api/me"))!;

    [Fact]
    public async Task New_phone_gets_an_account_with_the_gift_and_the_code_works_once()
    {
        await SendCode("09120000001");
        string code = _sms.Codes["09120000001"];

        await UseTokenOf(await Login("09120000001", code));

        Assert.Equal(100, (await Me()).Coins);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login("09120000001", code)).StatusCode);
    }

    [Fact]
    public async Task Code_dies_after_five_wrong_tries_and_cannot_be_resent_at_once()
    {
        await SendCode("09120000002");
        string code = _sms.Codes["09120000002"], wrong = code == "000000" ? "000001" : "000000";

        Assert.Equal(HttpStatusCode.TooManyRequests, (await SendCode("09120000002")).StatusCode);
        for (int i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login("09120000002", wrong)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login("09120000002", code)).StatusCode);
    }

    [Fact]
    public async Task Linked_phone_opens_the_same_account()
    {
        var ali = new { username = "ali", password = "mench1234" };
        await _client.PostAsJsonAsync("/api/auth/register", ali);
        await UseTokenOf(await _client.PostAsJsonAsync("/api/auth/login", ali));
        await SendCode("09120000003");
        var link = await _client.PostAsJsonAsync("/api/me/phone", new { phone = "09120000003", code = _sms.Codes["09120000003"] });
        Assert.Equal(HttpStatusCode.NoContent, link.StatusCode);

        await SendCode("09120000003");
        await UseTokenOf(await Login("09120000003", _sms.Codes["09120000003"]));

        Assert.Equal("ali", (await Me()).Username);
    }

    [Fact]
    public async Task Method_that_is_off_is_hidden_and_both_off_stops_the_server()
    {
        var noSms = _factory.WithWebHostBuilder(b => b.UseSetting("Login:Sms", "false")).CreateClient();
        var response = await noSms.PostAsJsonAsync("/api/auth/phone/code", new { phone = "09120000004" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        Assert.ThrowsAny<Exception>(() => _factory.WithWebHostBuilder(b =>
            b.UseSetting("Login:Sms", "false").UseSetting("Login:Password", "false")).CreateClient());
    }
}
