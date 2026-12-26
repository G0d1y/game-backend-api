using System.Net.Http.Headers;
using System.Net.Http.Json;
using GameBackend.Api.Auth;
using GameBackend.Api.Controllers;

namespace GameBackend.Tests;

// One logged-in player, as the game on a phone would see the API.
public record PlayerClient(HttpClient Http, int Id)
{
    public static async Task<PlayerClient> Create(ApiFactory factory, string username)
    {
        var http = factory.CreateClient();
        var registered = await http.PostAsJsonAsync("/api/auth/register", new { username, password = "mench1234" });
        var player = await registered.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<PlayerResponse>();
        var login = await http.PostAsJsonAsync("/api/auth/login", new { username, password = "mench1234" });
        var tokens = await login.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<TokenResponse>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        return new PlayerClient(http, player!.Id);
    }

    public async Task<int> Coins() => (await Http.GetFromJsonAsync<PlayerResponse>("/api/me"))!.Coins;

    public async Task<int> LedgerSum() => (await Http.GetFromJsonAsync<List<CoinLine>>("/api/me/coins"))!.Sum(l => l.Amount);

    public Task<HttpResponseMessage> Buy(string item, Guid? requestId = null) =>
        Http.PostAsJsonAsync($"/api/shop/{item}/buy", new { requestId = requestId ?? Guid.NewGuid() });

    public Task<HttpResponseMessage> Win(int coins, int points, Guid? requestId = null, string key = "development-only-server-key")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/server/results")
        {
            Content = JsonContent.Create(new { playerId = Id, requestId = requestId ?? Guid.NewGuid(), coins, points })
        };
        request.Headers.Add("X-Server-Key", key);
        return Http.SendAsync(request);
    }
}
