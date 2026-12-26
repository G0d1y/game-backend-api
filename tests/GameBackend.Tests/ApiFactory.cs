using GameBackend.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Tests;

// Runs the real API on its own throwaway database, so tests never touch the development data.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connection =
        $@"Server=(localdb)\MSSQLLocalDB;Database=GameBackendTests_{Guid.NewGuid():N};Integrated Security=true";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:GameDb", _connection).UseSetting("Limits:register", "10000");

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using var db = new GameDb(new DbContextOptionsBuilder<GameDb>().UseSqlServer(_connection).Options);
        await db.Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }
}
