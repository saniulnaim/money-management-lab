namespace StripeLab.Domain.Common;

/// <summary>Thrown when a domain rule (invariant) is broken.</summary>
public sealed class DomainException(string message) : Exception(message);
