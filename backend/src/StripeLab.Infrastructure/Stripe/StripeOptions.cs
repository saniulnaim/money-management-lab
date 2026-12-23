using System.ComponentModel.DataAnnotations;

namespace StripeLab.Infrastructure.Stripe;

public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Restricted key (rk_test_...). Keep it in user-secrets, never in appsettings.json.</summary>
    [Required]
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Sent as the Stripe-Version header on v1 calls.</summary>
    [Required]
    public string ApiVersion { get; set; } = "2026-09-30.endive";

    [Required]
    public string BaseUrl { get; set; } = "https://api.stripe.com/";
}
