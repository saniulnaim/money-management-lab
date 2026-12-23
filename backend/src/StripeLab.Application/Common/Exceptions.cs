namespace StripeLab.Application.Common;

/// <summary>Input from the client is invalid (maps to HTTP 400).</summary>
public sealed class ValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public ValidationException(string field, string error)
        : this(new Dictionary<string, string[]> { [field] = [error] }) { }
}

/// <summary>A requested resource does not exist (maps to HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Stripe returned an error. Carries Stripe's own error details back to the client.</summary>
public sealed class StripeApiException(
    int statusCode,
    string message,
    string? type,
    string? code,
    string? requestLogUrl) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string? Type { get; } = type;
    public string? Code { get; } = code;
    public string? RequestLogUrl { get; } = requestLogUrl;
}
