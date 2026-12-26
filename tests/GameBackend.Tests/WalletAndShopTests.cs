using System.Net;
using System.Net.Http.Json;
using GameBackend.Api.Controllers;

namespace GameBackend.Tests;

public class WalletAndShopTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Ledger_always_adds_up_to_the_balance()
    {
        var ali = await PlayerClient.Create(factory, "ali");
        await ali.Win(coins: 50, points: 10);
        await ali.Buy("red-pawn");

        Assert.Equal(100, await ali.Coins());
        Assert.Equal(100, await ali.LedgerSum());
        Assert.Contains("Z\"", await ali.Http.GetStringAsync("/api/me/coins"));
    }

    [Fact]
    public async Task Ten_simultaneous_purchases_with_money_for_one_give_one_item()
    {
        var sara = await PlayerClient.Create(factory, "sara");

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => sara.Buy("golden-dice")));

        Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await sara.Coins());
        Assert.Equal(0, await sara.LedgerSum());
        Assert.Equal("golden-dice", Assert.Single((await sara.Http.GetFromJsonAsync<string[]>("/api/me/items"))!));
    }

    [Fact]
    public async Task Same_purchase_sent_again_succeeds_but_is_paid_once()
    {
        var reza = await PlayerClient.Create(factory, "reza");
        var requestId = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => reza.Buy("golden-dice", requestId)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(0, await reza.Coins());
    }

    [Fact]
    public async Task Owned_item_is_not_sold_twice()
    {
        var mina = await PlayerClient.Create(factory, "mina");
        await mina.Buy("red-pawn");

        Assert.Equal(HttpStatusCode.Conflict, (await mina.Buy("red-pawn")).StatusCode);
        Assert.Equal(50, await mina.Coins());
    }

    [Fact]
    public async Task Prize_is_paid_once_and_only_to_the_real_game_server()
    {
        var omid = await PlayerClient.Create(factory, "omid");
        var requestId = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await omid.Win(500, 500, key: "guess")).StatusCode);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => omid.Win(50, 10, requestId)));

        Assert.Equal(150, await omid.Coins());
        Assert.Equal(10, (await omid.Http.GetFromJsonAsync<RankResponse>("/api/me/rank"))!.Score);
    }
}

public class LeaderboardTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Equal_scores_share_a_rank()
    {
        var first = await PlayerClient.Create(factory, "first");
        var second = await PlayerClient.Create(factory, "second");
        var third = await PlayerClient.Create(factory, "third");
        await first.Win(0, 30);
        await second.Win(0, 30);
        await third.Win(0, 10);

        var rows = await third.Http.GetFromJsonAsync<List<LeaderboardRow>>("/api/leaderboard");

        Assert.Equal([1, 1, 3], rows!.Select(r => r.Rank));
        Assert.Equal(3, (await third.Http.GetFromJsonAsync<RankResponse>("/api/me/rank"))!.Rank);
    }
}
