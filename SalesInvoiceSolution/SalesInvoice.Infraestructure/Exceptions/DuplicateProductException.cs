namespace SalesInvoice.Infrastructure.Exceptions;

public class DuplicateProductException : Exception
{
    public DuplicateProductException(string message) : base(message) { }
}
