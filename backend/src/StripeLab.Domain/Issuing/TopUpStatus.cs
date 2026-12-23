namespace StripeLab.Domain.Issuing;

/// <summary>
/// Mirrors Stripe's top-up statuses:
/// https://docs.stripe.com/api/topups/object#topup_object-status
/// </summary>
public enum TopUpStatus
{
    Unknown = 0,
    Pending,
    Succeeded,
    Failed,
    Canceled,
    Reversed,
}
