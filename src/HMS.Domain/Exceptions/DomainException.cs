namespace HMS.Domain.Exceptions;

/// <summary>
/// Represents a violation of a domain invariant or business rule.
/// </summary>
public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string message, string code = "DOMAIN_RULE_VIOLATION")
        : base(message)
    {
        Code = code;
    }
}
