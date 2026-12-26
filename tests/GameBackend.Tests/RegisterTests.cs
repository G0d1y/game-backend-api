using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;

namespace GameBackend.Tests;

public class RegisterTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Register(string username, string password) =>
        _client.PostAsJsonAsync("/api/auth/register", new { username, password });

    [Fact]
    public async Task New_player_is_created_without_leaking_the_password_hash()
    {
        var response = await Register("ali", "mench1234");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"username\":\"ali\"", body);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Player_is_still_there_after_a_server_restart()
    {
        Assert.Equal(HttpStatusCode.Created, (await Register("maryam", "mench1234")).StatusCode);

        using var restarted = factory.WithWebHostBuilder(_ => { });
        var response = await restarted.CreateClient().PostAsJsonAsync("/api/auth/register", new { username = "Maryam", password = "mench1234" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("reza", "short")]
    [InlineData("reza", "")]
    [InlineData("", "mench1234")]
    public async Task Invalid_input_is_rejected(string username, string password)
    {
        var response = await Register(username, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Only_one_of_many_simultaneous_requests_gets_the_username()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Register("sara", "mench1234")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task One_address_cannot_create_accounts_without_end()
    {
        using var strict = factory.WithWebHostBuilder(builder => builder.UseSetting("Limits:register", "2"));
        var client = strict.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (int i = 0; i < 3; i++)
            statuses.Add((await client.PostAsJsonAsync("/api/auth/register", new { username = "robot" + i, password = "mench1234" })).StatusCode);

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.TooManyRequests], statuses);
    }
}
