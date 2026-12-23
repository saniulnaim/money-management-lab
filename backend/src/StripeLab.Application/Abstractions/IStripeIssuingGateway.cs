using StripeLab.Domain.Issuing;

namespace StripeLab.Application.Abstractions;

/// <summary>
/// Port to the Stripe API. Application code only knows this interface;
/// the HTTP details live in Infrastructure.
/// </summary>
public interface IStripeIssuingGateway
{
    /// <summary>POST /v1/topups with destination_balance=issuing.</summary>
    Task<StripeTopUp> CreateIssuingTopUpAsync(
        long amount, string currency, string? description, string idempotencyKey, CancellationToken ct);

    /// <summary>GET /v1/topups/{id}.</summary>
    Task<StripeTopUp> GetTopUpAsync(string stripeTopUpId, CancellationToken ct);

    /// <summary>GET /v1/balance, issuing part only.</summary>
    Task<IReadOnlyList<StripeMoney>> GetIssuingBalanceAsync(CancellationToken ct);
}

public sealed record StripeTopUp(
    string Id,
    long Amount,
    string Currency,
    string? Description,
    TopUpStatus Status);

public sealed record StripeMoney(long Amount, string Currency);
