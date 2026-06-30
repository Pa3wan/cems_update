namespace CEMS.Web.Exceptions;

public class InvalidEventDateException : Exception
{
    public InvalidEventDateException()
        : base("Event date cannot be in the past.") { }

    public InvalidEventDateException(string message) : base(message) { }

    public InvalidEventDateException(string message, Exception inner) : base(message, inner) { }
}