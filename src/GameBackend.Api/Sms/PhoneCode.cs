namespace GameBackend.Api.Sms;

public class PhoneCode
{
    public required string Phone { get; set; }
    public required string CodeHash { get; set; }
    public DateTime SentAt { get; set; }
    public int Attempts { get; set; }
}
