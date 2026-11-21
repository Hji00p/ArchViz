namespace ArchViz.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule of a domain entity,
/// for example an invalid status transition.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
