using CEMS.Web.Models.Domain;
using CEMS.Web.Services.Algorithms;
using Xunit;

namespace CEMS.Tests.Algorithms;

public class EventSearchAlgorithmsTests
{
    private static Event MakeEvent(int id, string name, DateTime date, string description = "")
    {
        var ev = new Event(
            name: name,
            description: description,
            eventDate: date,
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: 10,
            organizerId: 1,
            allowWaitlist: false,
            waitlistCapacity: null);

        typeof(Event)
            .GetProperty("Id")!
            .SetValue(ev, id);

        return ev;
    }

    private static Event MakeEventWithVenue(int id, string name, DateTime date, string venueName)
    {
        var ev = MakeEvent(id, name, date);
        var venue = new Venue(venueName, "Test Address", 100);
        typeof(Venue).GetProperty("Id")!.SetValue(venue, id + 100);
        var eventVenue = new EventVenue(ev.Id, venue.Id);
        typeof(EventVenue).GetProperty("Venue")!.SetValue(eventVenue, venue);
        ev.EventVenues.Add(eventVenue);
        return ev;
    }

    private static Event MakeEventWithActivity(int id, string name, DateTime date, string activityName, string activityType)
    {
        var ev = MakeEvent(id, name, date);
        var activity = new Activity(activityName, activityType, "Test desc");
        typeof(Activity).GetProperty("Id")!.SetValue(activity, id + 200);
        var eventActivity = new EventActivity(ev.Id, activity.Id, 1);
        typeof(EventActivity).GetProperty("Activity")!.SetValue(eventActivity, activity);
        ev.EventActivities.Add(eventActivity);
        return ev;
    }

    // ════════════════════════════════════════════════════════════════════
    // InsertionSortByDate
    // ════════════════════════════════════════════════════════════════════

    [Fact]
    public void InsertionSortByDate_UnsortedList_ReturnsAscendingByDate()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "C Event", new DateTime(2026, 6, 15)),
            MakeEvent(2, "A Event", new DateTime(2026, 3, 1)),
            MakeEvent(3, "B Event", new DateTime(2026, 5, 10)),
        };

        EventSearchAlgorithms.InsertionSortByDate(events);

        Assert.True(events[0].EventDate <= events[1].EventDate);
        Assert.True(events[1].EventDate <= events[2].EventDate);
        Assert.Equal(new DateTime(2026, 3, 1), events[0].EventDate);
        Assert.Equal(new DateTime(2026, 5, 10), events[1].EventDate);
        Assert.Equal(new DateTime(2026, 6, 15), events[2].EventDate);
    }

    [Fact]
    public void InsertionSortByDate_AlreadySorted_NoChange()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "First",  new DateTime(2026, 1, 1)),
            MakeEvent(2, "Second", new DateTime(2026, 2, 1)),
            MakeEvent(3, "Third",  new DateTime(2026, 3, 1)),
        };

        EventSearchAlgorithms.InsertionSortByDate(events);

        Assert.Equal(new DateTime(2026, 1, 1), events[0].EventDate);
        Assert.Equal(new DateTime(2026, 2, 1), events[1].EventDate);
        Assert.Equal(new DateTime(2026, 3, 1), events[2].EventDate);
    }

    [Fact]
    public void InsertionSortByDate_SingleItem_ReturnsSingleItem()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "Solo", new DateTime(2026, 4, 1))
        };

        EventSearchAlgorithms.InsertionSortByDate(events);

        Assert.Single(events);
        Assert.Equal(new DateTime(2026, 4, 1), events[0].EventDate);
    }

    [Fact]
    public void InsertionSortByDate_EmptyList_ReturnsEmpty()
    {
        var events = new List<Event>();

        EventSearchAlgorithms.InsertionSortByDate(events);

        Assert.Empty(events);
    }

    // ════════════════════════════════════════════════════════════════════
    // BinarySearchByDate
    // ════════════════════════════════════════════════════════════════════

    [Fact]
    public void BinarySearchByDate_MatchExists_ReturnsCorrectEvent()
    {
        var target = new DateTime(2026, 5, 10);
        var events = new List<Event>
        {
            MakeEvent(1, "Early",  new DateTime(2026, 3, 1)),
            MakeEvent(2, "Middle", target),
            MakeEvent(3, "Late",   new DateTime(2026, 7, 1)),
        };

        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        Assert.Single(results);
        Assert.Equal("Middle", results[0].Name);
    }

    [Fact]
    public void BinarySearchByDate_MultipleEventsSameDate_WalkOutReturnsAll()
    {
        var sharedDate = new DateTime(2026, 8, 12);
        var events = new List<Event>
        {
            MakeEvent(1, "Career Fair", sharedDate),
            MakeEvent(2, "Game Night",  sharedDate),
            MakeEvent(3, "Solo Later",  new DateTime(2026, 9, 1)),
        };

        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, sharedDate);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, e => e.Name == "Career Fair");
        Assert.Contains(results, e => e.Name == "Game Night");
    }

    [Fact]
    public void BinarySearchByDate_NoMatch_ReturnsEmptyList()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "A", new DateTime(2026, 1, 1)),
            MakeEvent(2, "B", new DateTime(2026, 2, 1)),
            MakeEvent(3, "C", new DateTime(2026, 3, 1)),
        };

        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(
            events, new DateTime(2026, 6, 15));

        Assert.Empty(results);
    }

    [Fact]
    public void BinarySearchByDate_FirstElement_Found()
    {
        var target = new DateTime(2026, 1, 1);
        var events = new List<Event>
        {
            MakeEvent(1, "First",  target),
            MakeEvent(2, "Second", new DateTime(2026, 2, 1)),
            MakeEvent(3, "Third",  new DateTime(2026, 3, 1)),
        };

        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        Assert.Single(results);
        Assert.Equal("First", results[0].Name);
    }

    [Fact]
    public void BinarySearchByDate_LastElement_Found()
    {
        var target = new DateTime(2026, 12, 31);
        var events = new List<Event>
        {
            MakeEvent(1, "First",  new DateTime(2026, 1, 1)),
            MakeEvent(2, "Second", new DateTime(2026, 6, 1)),
            MakeEvent(3, "Last",   target),
        };

        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        Assert.Single(results);
        Assert.Equal("Last", results[0].Name);
    }

    // ════════════════════════════════════════════════════════════════════
    // LinearKeywordSearch — existing tests
    // ════════════════════════════════════════════════════════════════════

    [Fact]
    public void LinearKeywordSearch_CaseInsensitiveMatch_ReturnsCorrectEvents()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "HACKATHON KICKOFF", new DateTime(2026, 5, 1)),
            MakeEvent(2, "Career Fair",        new DateTime(2026, 5, 2)),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "hackathon");

        Assert.Single(results);
        Assert.Equal("HACKATHON KICKOFF", results[0].Name);
    }

    [Fact]
    public void LinearKeywordSearch_MatchesInDescription_ReturnsEvent()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "Event A", new DateTime(2026, 5, 1), "A workshop on robotics"),
            MakeEvent(2, "Event B", new DateTime(2026, 5, 2), "A talk about literature"),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "robotics");

        Assert.Single(results);
        Assert.Equal("Event A", results[0].Name);
    }

    [Fact]
    public void LinearKeywordSearch_NoMatch_ReturnsEmptyList()
    {
        var events = new List<Event>
        {
            MakeEvent(1, "Event A", new DateTime(2026, 5, 1)),
            MakeEvent(2, "Event B", new DateTime(2026, 5, 2)),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "quantum");

        Assert.Empty(results);
    }

    // ════════════════════════════════════════════════════════════════════
    // LinearKeywordSearch — NEW tests for venue/activity/type matching
    // ════════════════════════════════════════════════════════════════════

    [Fact]
    public void LinearKeywordSearch_MatchesVenueName_ReturnsEvent()
    {
        var events = new List<Event>
        {
            MakeEventWithVenue(1, "Tech Talk", new DateTime(2026, 5, 1), "Main Hall"),
            MakeEvent(2, "Art Show", new DateTime(2026, 5, 2)),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "main hall");

        Assert.Single(results);
        Assert.Equal("Tech Talk", results[0].Name);
    }

    [Fact]
    public void LinearKeywordSearch_MatchesActivityName_ReturnsEvent()
    {
        var events = new List<Event>
        {
            MakeEventWithActivity(1, "Spring Fair", new DateTime(2026, 5, 1), "AI Workshop", "Workshop"),
            MakeEvent(2, "Winter Gala", new DateTime(2026, 5, 2)),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "AI Workshop");

        Assert.Single(results);
        Assert.Equal("Spring Fair", results[0].Name);
    }

    [Fact]
    public void LinearKeywordSearch_MatchesActivityType_ReturnsEvent()
    {
        var events = new List<Event>
        {
            MakeEventWithActivity(1, "Spring Fair", new DateTime(2026, 5, 1), "Robotics 101", "Workshop"),
            MakeEvent(2, "Winter Gala", new DateTime(2026, 5, 2)),
        };

        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "workshop");

        Assert.Single(results);
        Assert.Equal("Spring Fair", results[0].Name);
    }
}