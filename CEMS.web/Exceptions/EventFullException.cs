namespace CEMS.Web.Exceptions;

public class EventFullException : Exception
{
    public EventFullException()
        : base("This event is already at full capacity and waitlisting is not allowed.") { }

    public EventFullException(string message) : base(message) { }

    public EventFullException(string message, Exception inner) : base(message, inner) { }
}