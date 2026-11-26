using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using UrbanMart.Application;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class OtpService(StoreDb db, IEmailSender sender, IConfiguration config, TimeProvider time)
{
    private string SigningSecret()
    {
        var secret = config["Otp:HashKey"];
        if (secret is null || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("OTP signing is unavailable.");
        return secret;
    }

    public async Task<bool> SendAsync(string address, CancellationToken ct)
    {
        var email = address.Trim().ToLowerInvariant();
        var now = time.GetUtcNow();
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        OtpCode challenge;
        await using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            var last = await db.OtpCodes.Where(x => x.Email == email).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
            if (last is not null && last.CreatedAt > now.AddSeconds(-30)) return false;
            if (await db.OtpCodes.CountAsync(x => x.Email == email && x.CreatedAt >= now.AddHours(-1), ct) >= 5)
                return false;
            challenge = new OtpCode { Email = email, CreatedAt = now, ExpiresAt = now + OtpPolicy.Lifetime };
            db.OtpCodes.Add(challenge);
            await db.SaveChangesAsync(ct);
            challenge.CodeHash = OtpPolicy.Digest(SigningSecret(), email, challenge.Id, code);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        try { await sender.SendOtpAsync(email, code, ct); }
        catch
        {
            await db.OtpCodes.Where(x => x.Id == challenge.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Consumed, true), CancellationToken.None);
            throw;
        }
        return true;
    }

    public async Task<User?> VerifyAsync(VerifyOtpRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var challenge = await db.OtpCodes.Where(x => x.Email == email).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (challenge is null || !OtpPolicy.CanVerify(challenge, time.GetUtcNow()))
            return null;

        challenge.Attempts++;
        if (!OtpPolicy.Matches(challenge, SigningSecret(), request.Otp))
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return null;
        }

        challenge.Consumed = true;
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);
        if (user is null)
        {
            user = new User { Email = email, CreatedAt = time.GetUtcNow() };
            db.Users.Add(user);
        }
        user.IsVerified = true;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return user;
    }
}
