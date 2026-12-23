using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StripeLab.Application.Common;
using StripeLab.Domain.Common;

namespace StripeLab.Api.Infrastructure;

/// <summary>Turns application exceptions into RFC 7807 ProblemDetails responses.</summary>
internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem = exception switch
        {
            ValidationException v => new ValidationProblemDetails(v.Errors.ToDictionary(e => e.Key, e => e.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = v.Message,
            },
            DomainException d => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Domain rule violated",
                Detail = d.Message,
            },
            NotFoundException n => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not found",
                Detail = n.Message,
            },
            StripeApiException s => StripeProblem(s),
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Unexpected error",
            },
        };

        if (problem.Status >= 500)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogWarning("Request failed: {Message}", exception.Message);

        http.Response.StatusCode = problem.Status ?? 500;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails StripeProblem(StripeApiException s)
    {
        // 4xx from Stripe = our request was wrong (bad params, missing permission) → pass through.
        // 5xx from Stripe = upstream failure → 502 Bad Gateway.
        var status = s.StatusCode is >= 400 and < 500 ? s.StatusCode : StatusCodes.Status502BadGateway;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = "Stripe API error",
            Detail = s.Message,
        };
        problem.Extensions["stripeErrorType"] = s.Type;
        problem.Extensions["stripeErrorCode"] = s.Code;
        problem.Extensions["stripeRequestLogUrl"] = s.RequestLogUrl;

        // Restricted key is missing a permission → tell the UI exactly which one and where to fix it.
        // Stripe message: "... Enabling Balance Read ('balance_read') permissions on this key ...
        //                  You can edit permissions at https://dashboard.stripe.com/...".
        if (s.Code == "more_permissions_required" || s.Message.Contains("Permission denied", StringComparison.Ordinal))
        {
            problem.Extensions["missingPermissions"] = MissingPermissionRegex().Matches(s.Message)
                .Select(m => new { name = m.Groups["name"].Value, code = m.Groups["code"].Value })
                .ToList();
            problem.Extensions["permissionsEditUrl"] = EditUrlRegex().Match(s.Message) is { Success: true } url
                ? url.Groups["url"].Value
                : "https://dashboard.stripe.com/test/apikeys";
        }

        return problem;
    }

    // Matches "Balance Read ('balance_read')" after "Enabling", "," or "and".
    [GeneratedRegex(@"(?<=(?:Enabling|,|and) )(?<name>[A-Z][\w\- ]*?) \('(?<code>[a-z_]+)'\)")]
    private static partial Regex MissingPermissionRegex();

    [GeneratedRegex(@"edit permissions at (?<url>https://\S+)")]
    private static partial Regex EditUrlRegex();
}
