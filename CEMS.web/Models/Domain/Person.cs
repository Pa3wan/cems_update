namespace CEMS.Web.Models.Domain;

// Abstract base — Level 1. Can never be instantiated directly.
public abstract class Person
{
    public int Id { get; protected set; }
    public string FullName { get; protected set; } = string.Empty;

    protected Person() { } // required by EF Core for materialization

    protected Person(string fullName)
    {
        FullName = fullName;
    }

    // Polymorphism: each subclass overrides this with its own behaviour
    public abstract string GetDashboardSummary();
}