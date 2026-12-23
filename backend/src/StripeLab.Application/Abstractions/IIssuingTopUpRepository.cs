using StripeLab.Domain.Issuing;

namespace StripeLab.Application.Abstractions;

public interface IIssuingTopUpRepository
{
    Task<IssuingTopUp?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IssuingTopUp?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct);
    Task<IReadOnlyList<IssuingTopUp>> ListAsync(CancellationToken ct);
    void Add(IssuingTopUp topUp);
    Task SaveChangesAsync(CancellationToken ct);
}
