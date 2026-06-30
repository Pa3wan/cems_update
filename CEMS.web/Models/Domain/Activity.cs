namespace CEMS.Web.Models.Domain;

public class Activity
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty; // e.g. Workshop, Talk, Game
    public string Description { get; private set; } = string.Empty;

    public ICollection<EventActivity> EventActivities { get; set; } = new List<EventActivity>();

    private Activity() { } // EF Core

    public Activity(string name, string type, string description)
    {
        Name = name;
        Type = type;
        Description = description;
    }

    public void UpdateDetails(string name, string type, string description)
    {
        Name = name;
        Type = type;
        Description = description;
    }
}