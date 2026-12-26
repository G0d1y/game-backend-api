using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GameBackend.Api.Auth;
using GameBackend.Api.Controllers;

namespace GameBackend.Tests;

public class LoginTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Login(string username, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { username, password });

    private async Task<TokenResponse> RegisterAndLogin(string username)
    {
        (await _client.PostAsJsonAsync("/api/auth/register", new { username, password = "mench1234" })).EnsureSuccessStatusCode();
        return (await (await Login(username, "mench1234")).Content.ReadFromJsonAsync<TokenResponse>())!;
    }

    private Task<HttpResponseMessage> Me(string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request);
    }

    [Fact]
    public async Task Token_opens_the_profile_of_its_own_player()
    {
        var tokens = await RegisterAndLogin("ali");

        var me = await (await Me(tokens.AccessToken)).Content.ReadFromJsonAsync<PlayerResponse>();

        Assert.Equal("ali", me!.Username);
    }

    [Fact]
    public async Task Missing_or_tampered_token_is_rejected()
    {
        var parts = (await RegisterAndLogin("reza")).AccessToken.Split('.');
        var other = (await RegisterAndLogin("hacker")).AccessToken.Split('.');

        Assert.Equal(HttpStatusCode.Unauthorized, (await Me(null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Me($"{other[0]}.{parts[1]}.{other[2]}")).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_name_look_the_same()
    {
        await RegisterAndLogin("sara");

        var wrong = await Login("sara", "wrong-password");
        var unknown = await Login("nobody", "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_works_only_once_even_when_used_simultaneously()
    {
        var tokens = await RegisterAndLogin("maryam");

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = tokens.RefreshToken })));

        var ok = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized));
        var fresh = await ok.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.Equal(HttpStatusCode.OK, (await Me(fresh!.AccessToken)).StatusCode);
    }
}

public class LoginLimitTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Password_guessing_is_stopped_after_ten_tries()
    {
        var client = factory.CreateClient();
        HttpStatusCode last = default;
        for (int i = 0; i < 11; i++)
            last = (await client.PostAsJsonAsync("/api/auth/login", new { username = "ali", password = "guess" + i })).StatusCode;

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }
}
