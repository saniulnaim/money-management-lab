namespace StripeLab.Application.Issuing.TopUps;

/// <param name="Amount">Smallest currency unit (cents). 100000 = $1,000.00.</param>
public sealed record CreateIssuingTopUpRequest(long Amount, string Currency, string? Description);

public sealed record IssuingTopUpDto(
    Guid Id,
    string StripeTopUpId,
    long Amount,
    string Currency,
    string? Description,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record MoneyDto(long Amount, string Currency);

public sealed record IssuingBalanceDto(IReadOnlyList<MoneyDto> Available);
