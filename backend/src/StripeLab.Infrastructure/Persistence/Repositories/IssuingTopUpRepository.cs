using Microsoft.EntityFrameworkCore;
using StripeLab.Application.Abstractions;
using StripeLab.Domain.Issuing;

namespace StripeLab.Infrastructure.Persistence.Repositories;

internal sealed class IssuingTopUpRepository(AppDbContext db) : IIssuingTopUpRepository
{
    public Task<IssuingTopUp?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.IssuingTopUps.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<IssuingTopUp?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct) =>
        db.IssuingTopUps.FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, ct);

    public async Task<IReadOnlyList<IssuingTopUp>> ListAsync(CancellationToken ct) =>
        await db.IssuingTopUps.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public void Add(IssuingTopUp topUp) => db.IssuingTopUps.Add(topUp);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
