using System.Security.Cryptography;
using System.Text;
using UrbanMart.Domain;

namespace UrbanMart.Application;

public static class OtpPolicy
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    public static bool CanVerify(OtpCode challenge, DateTimeOffset now) =>
        !challenge.Consumed && challenge.Attempts < MaxAttempts && now < challenge.ExpiresAt;

    public static byte[] Digest(string secret, string email, long challengeId, string code) =>
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{email}:{challengeId}:{code}"));

    public static bool Matches(OtpCode challenge, string secret, string code) =>
        CryptographicOperations.FixedTimeEquals(challenge.CodeHash, Digest(secret, challenge.Email, challenge.Id, code));
}
