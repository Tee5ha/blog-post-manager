namespace BlogManager.Domain.Common;

public class DomainException : Exception
{
    public DomainException(string field, string message)
        : base(message)
    {
        Field = field;
    }

    public DomainException()
    {
        Field = string.Empty;
    }

    public DomainException(string message)
        : base(message)
    {
        Field = string.Empty;
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
        Field = string.Empty;
    }

    public string Field { get; }
}
