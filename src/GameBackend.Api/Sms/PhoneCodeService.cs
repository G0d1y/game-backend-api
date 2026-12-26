using System.Security.Cryptography;
using System.Text;
using GameBackend.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GameBackend.Api.Sms;

public class PhoneCodeService(GameDb db, ISmsSender sms, SymmetricSecurityKey key)
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);

    // Returns false when a code was sent to this phone less than a minute ago.
    public async Task<bool> SendAsync(string phone)
    {
        string code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        string hash = Hash(phone, code);
        DateTime now = DateTime.UtcNow, resendBefore = now - ResendDelay;

        int replaced = await db.PhoneCodes.Where(c => c.Phone == phone && c.SentAt < resendBefore)
            .ExecuteUpdateAsync(set => set
                .SetProperty(c => c.CodeHash, hash)
                .SetProperty(c => c.SentAt, now)
                .SetProperty(c => c.Attempts, 0));
        if (replaced == 0)
        {
            db.PhoneCodes.Add(new PhoneCode { Phone = phone, CodeHash = hash, SentAt = now });
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException e) when (e.IsDuplicate()) { return false; }
        }

        await sms.SendAsync(phone, $"Your code: {code}");
        return true;
    }

    // A correct code works once. Every try is counted before the code is compared, so guessing in parallel does not help.
    public async Task<bool> UseAsync(string phone, string code)
    {
        DateTime sentAfter = DateTime.UtcNow - Lifetime;
        int counted = await db.PhoneCodes
            .Where(c => c.Phone == phone && c.SentAt > sentAfter && c.Attempts < MaxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Attempts, c => c.Attempts + 1));
        if (counted == 0) return false;

        string hash = Hash(phone, code);
        return await db.PhoneCodes.Where(c => c.Phone == phone && c.CodeHash == hash).ExecuteDeleteAsync() == 1;
    }

    // Six digits are easy to guess from a plain hash, so the hash also needs the server's secret key.
    private string Hash(string phone, string code) =>
        Convert.ToHexString(HMACSHA256.HashData(key.Key, Encoding.UTF8.GetBytes($"{phone}:{code}")));
}
