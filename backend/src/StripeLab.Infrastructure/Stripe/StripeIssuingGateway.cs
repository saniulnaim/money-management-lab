using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using StripeLab.Application.Abstractions;
using StripeLab.Application.Common;
using StripeLab.Domain.Issuing;

namespace StripeLab.Infrastructure.Stripe;

/// <summary>
/// Calls the Stripe REST API directly with HttpClient (the same requests you made with curl),
/// so every header and form field is visible. Auth + Stripe-Version headers are set in DependencyInjection.
/// </summary>
internal sealed class StripeIssuingGateway(HttpClient http) : IStripeIssuingGateway
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async Task<StripeTopUp> CreateIssuingTopUpAsync(
        long amount, string currency, string? description, string idempotencyKey, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["amount"] = amount.ToString(),
            ["currency"] = currency,
            // This is what sends the money to the Issuing balance instead of the payments balance.
            ["destination_balance"] = "issuing",
        };
        if (description is not null) form["description"] = description;

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/topups")
        {
            Content = new FormUrlEncodedContent(form),
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        var topUp = await SendAsync<TopUpResponse>(request, ct);
        return ToStripeTopUp(topUp);
    }

    public async Task<StripeTopUp> GetTopUpAsync(string stripeTopUpId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"v1/topups/{Uri.EscapeDataString(stripeTopUpId)}");
        var topUp = await SendAsync<TopUpResponse>(request, ct);
        return ToStripeTopUp(topUp);
    }

    public async Task<IReadOnlyList<StripeMoney>> GetIssuingBalanceAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "v1/balance");
        var balance = await SendAsync<BalanceResponse>(request, ct);

        return balance.Issuing?.Available.Select(a => new StripeMoney(a.Amount, a.Currency)).ToList()
               ?? [];
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        using var response = await http.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            StripeErrorEnvelope? envelope = null;
            try { envelope = await response.Content.ReadFromJsonAsync<StripeErrorEnvelope>(Json, ct); }
            catch (JsonException) { /* non-JSON error body */ }

            var error = envelope?.Error;
            throw new StripeApiException(
                (int)response.StatusCode,
                error?.Message ?? $"Stripe returned HTTP {(int)response.StatusCode}.",
                error?.Type,
                error?.Code,
                error?.RequestLogUrl);
        }

        return await response.Content.ReadFromJsonAsync<T>(Json, ct)
               ?? throw new InvalidOperationException("Stripe returned an empty response.");
    }

    private static StripeTopUp ToStripeTopUp(TopUpResponse t) =>
        new(t.Id, t.Amount, t.Currency, t.Description, ParseStatus(t.Status));

    private static TopUpStatus ParseStatus(string? status) => status switch
    {
        "pending" => TopUpStatus.Pending,
        "succeeded" => TopUpStatus.Succeeded,
        "failed" => TopUpStatus.Failed,
        "canceled" => TopUpStatus.Canceled,
        "reversed" => TopUpStatus.Reversed,
        _ => TopUpStatus.Unknown,
    };

    // ---- Stripe JSON shapes (only the fields we use) ----

    private sealed record TopUpResponse(string Id, long Amount, string Currency, string? Description, string? Status);

    private sealed record BalanceResponse(BalanceIssuing? Issuing);

    private sealed record BalanceIssuing(List<BalanceAmount> Available);

    private sealed record BalanceAmount(long Amount, string Currency);

    private sealed record StripeErrorEnvelope(StripeError? Error);

    private sealed record StripeError(
        string? Message,
        string? Type,
        string? Code,
        [property: JsonPropertyName("request_log_url")] string? RequestLogUrl);
}
