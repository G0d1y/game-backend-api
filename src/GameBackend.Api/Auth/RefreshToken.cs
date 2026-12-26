namespace GameBackend.Api.Auth;

public class RefreshToken
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
}
