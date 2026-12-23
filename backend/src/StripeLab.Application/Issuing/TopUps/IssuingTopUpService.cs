using StripeLab.Application.Abstractions;
using StripeLab.Application.Common;
using StripeLab.Domain.Issuing;

namespace StripeLab.Application.Issuing.TopUps;

/// <summary>
/// Use cases for funding the Issuing balance:
/// create a top-up, list saved top-ups, refresh a top-up's status from Stripe, and read the balance.
/// </summary>
public sealed class IssuingTopUpService(
    IStripeIssuingGateway stripe,
    IIssuingTopUpRepository repository,
    TimeProvider clock)
{
    // Sandbox guard rails: $1.00 to $100,000.00
    public const long MinAmount = 100;
    public const long MaxAmount = 10_000_000;
    private static readonly HashSet<string> SupportedCurrencies = ["usd"];

    public async Task<IssuingTopUpDto> CreateAsync(
        CreateIssuingTopUpRequest request, string? idempotencyKey, CancellationToken ct)
    {
        Validate(request);

        // The client sends one key per "submit". If the same key comes again (double click, retry),
        // return the top-up we already created instead of creating a second one.
        var key = string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.NewGuid().ToString() : idempotencyKey.Trim();
        var existing = await repository.GetByIdempotencyKeyAsync(key, ct);
        if (existing is not null) return ToDto(existing);

        var currency = request.Currency.Trim().ToLowerInvariant();
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        // Stripe also receives the key, so even if our DB write fails, retrying will not double-fund.
        var created = await stripe.CreateIssuingTopUpAsync(request.Amount, currency, description, key, ct);

        var topUp = IssuingTopUp.Create(
            created.Id, created.Amount, created.Currency, created.Description,
            created.Status, key, clock.GetUtcNow());

        repository.Add(topUp);
        await repository.SaveChangesAsync(ct);

        return ToDto(topUp);
    }

    public async Task<IReadOnlyList<IssuingTopUpDto>> ListAsync(CancellationToken ct)
    {
        var topUps = await repository.ListAsync(ct);
        return topUps.Select(ToDto).ToList();
    }

    /// <summary>Pulls the latest status from Stripe (a pending top-up can later succeed or fail).</summary>
    public async Task<IssuingTopUpDto> RefreshAsync(Guid id, CancellationToken ct)
    {
        var topUp = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Top-up {id} was not found.");

        var latest = await stripe.GetTopUpAsync(topUp.StripeTopUpId, ct);
        topUp.UpdateStatus(latest.Status, clock.GetUtcNow());
        await repository.SaveChangesAsync(ct);

        return ToDto(topUp);
    }

    public async Task<IssuingBalanceDto> GetBalanceAsync(CancellationToken ct)
    {
        var available = await stripe.GetIssuingBalanceAsync(ct);
        return new IssuingBalanceDto(available.Select(m => new MoneyDto(m.Amount, m.Currency)).ToList());
    }

    private static void Validate(CreateIssuingTopUpRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Amount is < MinAmount or > MaxAmount)
            errors[nameof(request.Amount)] =
                [$"Amount must be between {MinAmount} and {MaxAmount} (in cents)."];

        if (string.IsNullOrWhiteSpace(request.Currency) ||
            !SupportedCurrencies.Contains(request.Currency.Trim().ToLowerInvariant()))
            errors[nameof(request.Currency)] = ["Only USD is supported for the Issuing balance in this sandbox."];

        if (request.Description is { Length: > 200 })
            errors[nameof(request.Description)] = ["Description must be 200 characters or fewer."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static IssuingTopUpDto ToDto(IssuingTopUp t) => new(
        t.Id, t.StripeTopUpId, t.Amount, t.Currency, t.Description,
        t.Status.ToString().ToLowerInvariant(), t.CreatedAt, t.UpdatedAt);
}
