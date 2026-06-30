namespace CEMS.Web.Models.Domain;

public class Venue
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public int Capacity { get; private set; }

    public ICollection<EventVenue> EventVenues { get; set; } = new List<EventVenue>();

    private Venue() { } // EF Core

    public Venue(string name, string address, int capacity)
    {
        Name = name;
        Address = address;
        Capacity = capacity;
    }

    public void UpdateDetails(string name, string address, int capacity)
    {
        Name = name;
        Address = address;
        Capacity = capacity;
    }
}