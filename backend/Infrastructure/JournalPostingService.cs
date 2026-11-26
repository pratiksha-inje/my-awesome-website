using System.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class JournalPostingService(StoreDb db, TimeProvider time) : IJournalPostingService
{
    public async Task<int> PostAsync(JournalEntryRequest request, CancellationToken ct = default)
    {
        await new JournalValidator().ValidateAndThrowAsync(request, ct);
        // Join the caller's transaction so stock, invoices, payments and journals commit together.
        var own = db.Database.CurrentTransaction is null;
        await using var tx = own ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var existing = await db.Set<JournalEntry>().SingleOrDefaultAsync(x =>
            x.ReferenceType == request.ReferenceType && x.ReferenceId == request.ReferenceId, ct);
        if (existing is not null)
            throw new InvalidOperationException("A journal already exists for this event.");
        var ids = request.Lines.Select(x => x.AccountId).Distinct().ToArray();
        if (await db.Set<Account>().CountAsync(x => ids.Contains(x.Id) && x.IsActive, ct) != ids.Length)
            throw new ValidationException("All accounts must exist and be active.");
        var entry = new JournalEntry
        {
            EntryDate = request.EntryDate, ReferenceType = request.ReferenceType, ReferenceId = request.ReferenceId,
            Description = request.Description, CreatedAt = time.GetUtcNow(), Posted = false,
            Lines = request.Lines.Select(x => new JournalLine { AccountId = x.AccountId, Debit = x.Debit,
                Credit = x.Credit, TaxCode = x.TaxCode }).ToList()
        };
        db.Add(entry);
        await db.SaveChangesAsync(ct);
        entry.Posted = true;
        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return entry.Id;
    }
}
