using StripeLab.Domain.Common;

namespace StripeLab.Domain.Issuing;

/// <summary>
/// A top-up that moves (test) money into the Issuing balance.
/// Cards spend from the Issuing balance, so it must be funded before any authorization can be approved.
/// </summary>
public sealed class IssuingTopUp
{
    public Guid Id { get; private set; }

    /// <summary>Stripe object id, e.g. tu_123.</summary>
    public string StripeTopUpId { get; private set; } = null!;

    /// <summary>Amount in the smallest currency unit (cents for USD).</summary>
    public long Amount { get; private set; }

    /// <summary>Lowercase ISO currency code, e.g. "usd".</summary>
    public string Currency { get; private set; } = null!;

    public string? Description { get; private set; }

    public TopUpStatus Status { get; private set; }

    /// <summary>Key sent to Stripe as the Idempotency-Key header; makes retries safe.</summary>
    public string IdempotencyKey { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private IssuingTopUp() { } // EF Core

    public static IssuingTopUp Create(
        string stripeTopUpId,
        long amount,
        string currency,
        string? description,
        TopUpStatus status,
        string idempotencyKey,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(stripeTopUpId))
            throw new DomainException("Stripe top-up id is required.");
        if (amount <= 0)
            throw new DomainException("Top-up amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new DomainException("Currency must be a 3-letter ISO code.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException("Idempotency key is required.");

        return new IssuingTopUp
        {
            Id = Guid.NewGuid(),
            StripeTopUpId = stripeTopUpId,
            Amount = amount,
            Currency = currency.ToLowerInvariant(),
            Description = description,
            Status = status,
            IdempotencyKey = idempotencyKey,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void UpdateStatus(TopUpStatus status, DateTimeOffset now)
    {
        if (Status == status) return;
        Status = status;
        UpdatedAt = now;
    }
}
