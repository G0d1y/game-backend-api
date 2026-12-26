using System.Net.Http.Json;
using GameBackend.Api.Controllers;

namespace GameBackend.Tests;

public class DiceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Roll_returns_only_1_to_6()
    {
        var client = factory.CreateClient();
        for (int i = 0; i < 200; i++)
        {
            var response = await client.PostAsync("/api/dice/roll", null);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<RollResult>();
            Assert.InRange(result!.Value, 1, 6);
        }
    }
}
