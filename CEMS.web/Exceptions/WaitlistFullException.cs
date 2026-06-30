namespace CEMS.Web.Exceptions;

public class WaitlistFullException : Exception
{
    public WaitlistFullException()
        : base("This event's waitlist is also full — no more registrations can be accepted.") { }

    public WaitlistFullException(string message) : base(message) { }

    public WaitlistFullException(string message, Exception inner) : base(message, inner) { }
}