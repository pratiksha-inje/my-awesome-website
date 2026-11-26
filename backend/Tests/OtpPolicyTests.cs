using UrbanMart.Application;
using UrbanMart.Domain;
using Xunit;

namespace UrbanMart.Tests;

public sealed class OtpPolicyTests
{
    [Fact]
    public void OnlyTheCorrectCodeMatchesTheStoredHash()
    {
        const string key = "unit-test-otp-signing-key-not-a-real-secret";
        var challenge = new OtpCode { Email = "customer@example.invalid", Id = 37 };
        challenge.CodeHash = OtpPolicy.Digest(key, challenge.Email, challenge.Id, "004212");
        Assert.True(OtpPolicy.Matches(challenge, key, "004212"));
        Assert.False(OtpPolicy.Matches(challenge, key, "004213"));
        challenge.Id++;
        Assert.False(OtpPolicy.Matches(challenge, key, "004212"));
    }

    [Theory]
    [InlineData(4, false, 299, true)]
    [InlineData(5, false, 299, false)]
    [InlineData(0, true, 299, false)]
    [InlineData(0, false, 300, false)]
    public void VerificationHonorsAttemptsConsumptionAndExpiry(int attempts, bool consumed, int age, bool allowed)
    {
        var created = DateTimeOffset.UnixEpoch;
        var challenge = new OtpCode { Attempts = attempts, Consumed = consumed, ExpiresAt = created + OtpPolicy.Lifetime };
        Assert.Equal(allowed, OtpPolicy.CanVerify(challenge, created.AddSeconds(age)));
    }
}
