using GameBackend.Api.Auth;
using GameBackend.Api.Players;
using GameBackend.Api.Shop;
using GameBackend.Api.Sms;
using GameBackend.Api.Wallet;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Api.Data;

public class GameDb(DbContextOptions<GameDb> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<CoinTransaction> CoinTransactions => Set<CoinTransaction>();
    public DbSet<ShopItem> ShopItems => Set<ShopItem>();
    public DbSet<OwnedItem> OwnedItems => Set<OwnedItem>();
    public DbSet<PhoneCode> PhoneCodes => Set<PhoneCode>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Player>(player =>
        {
            // The collation makes "Ali" and "ali" the same name on every server.
            player.Property(p => p.Username).HasMaxLength(20).UseCollation("Latin1_General_100_CI_AS");
            player.HasIndex(p => p.Username).IsUnique();
            player.Property(p => p.Phone).HasMaxLength(11);
            player.HasIndex(p => p.Phone).IsUnique();
            player.HasIndex(p => p.Score);
            player.ToTable(table => table.HasCheckConstraint("CK_Players_Coins", "[Coins] >= 0"));
        });

        model.Entity<RefreshToken>(token =>
        {
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasOne<Player>().WithMany().HasForeignKey(t => t.PlayerId);
        });

        model.Entity<CoinTransaction>(line =>
        {
            line.Property(t => t.Reason).HasMaxLength(60);
            line.HasIndex(t => new { t.PlayerId, t.RequestId }).IsUnique();
        });

        model.Entity<PhoneCode>(code =>
        {
            code.HasKey(c => c.Phone);
            code.Property(c => c.Phone).HasMaxLength(11);
            code.Property(c => c.CodeHash).HasMaxLength(64);
        });

        model.Entity<ShopItem>(item =>
        {
            item.Property(i => i.Id).HasMaxLength(40);
            item.Property(i => i.Name).HasMaxLength(60);
            item.ToTable(table => table.HasCheckConstraint("CK_ShopItems_Price", "[Price] >= 0"));
            item.HasData(
                new ShopItem { Id = "red-pawn", Name = "Red pawn", Price = 50 },
                new ShopItem { Id = "golden-dice", Name = "Golden dice", Price = 100 },
                new ShopItem { Id = "dragon-avatar", Name = "Dragon avatar", Price = 500 });
        });

        model.Entity<OwnedItem>(owned =>
        {
            owned.HasKey(o => new { o.PlayerId, o.ItemId });
            owned.HasOne<Player>().WithMany().HasForeignKey(o => o.PlayerId);
            owned.HasOne<ShopItem>().WithMany().HasForeignKey(o => o.ItemId);
        });
    }
}
