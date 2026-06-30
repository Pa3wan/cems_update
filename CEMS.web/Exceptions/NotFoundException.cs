namespace CEMS.Web.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException()
        : base("The requested item could not be found.") { }

    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string message, Exception inner) : base(message, inner) { }
}