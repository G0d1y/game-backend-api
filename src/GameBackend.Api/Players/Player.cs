namespace GameBackend.Api.Players;

public class Player
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = "";
    public int Coins { get; set; }
    public long Score { get; set; }
}
