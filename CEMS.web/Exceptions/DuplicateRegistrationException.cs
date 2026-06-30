namespace CEMS.Web.Exceptions;

public class DuplicateRegistrationException : Exception
{
    public DuplicateRegistrationException()
        : base("You already have an active registration for this event.") { }

    public DuplicateRegistrationException(string message) : base(message) { }

    public DuplicateRegistrationException(string message, Exception inner) : base(message, inner) { }
}