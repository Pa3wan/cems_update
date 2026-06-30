using CEMS.Web.Models.Domain;
using CEMS.Web.Services.Algorithms;
using Xunit;

namespace CEMS.Tests.Algorithms;

/// <summary>
/// Tests for EventSearchAlgorithms — PRD Section 8.2.
/// No mocks needed — all three methods are static and operate on plain List[Event].
/// Verifies: InsertionSortByDate (in-place sort), BinarySearchByDate (walk-out),
/// and LinearKeywordSearch (case-insensitive Name + Description scan).
/// </summary>
public class EventSearchAlgorithmsTests
{
    // ── Helper ────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a minimal Event with only the fields the algorithms read:
    /// EventDate, Name, Description. Id is set via reflection.
    /// </summary>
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

    // ════════════════════════════════════════════════════════════════════
    // InsertionSortByDate — Tests 16-19
    // ════════════════════════════════════════════════════════════════════

    // ── Test 16 ──────────────────────────────────────────────────────────
    [Fact]
    public void InsertionSortByDate_UnsortedList_ReturnsAscendingByDate()
    {
        // Arrange — deliberately out of order
        var events = new List<Event>
        {
            MakeEvent(1, "C Event", new DateTime(2026, 6, 15)),
            MakeEvent(2, "A Event", new DateTime(2026, 3, 1)),
            MakeEvent(3, "B Event", new DateTime(2026, 5, 10)),
        };

        // Act
        EventSearchAlgorithms.InsertionSortByDate(events);

        // Assert — strictly ascending
        Assert.True(events[0].EventDate <= events[1].EventDate);
        Assert.True(events[1].EventDate <= events[2].EventDate);
        Assert.Equal(new DateTime(2026, 3, 1), events[0].EventDate);
        Assert.Equal(new DateTime(2026, 5, 10), events[1].EventDate);
        Assert.Equal(new DateTime(2026, 6, 15), events[2].EventDate);
    }

    // ── Test 17 ──────────────────────────────────────────────────────────
    [Fact]
    public void InsertionSortByDate_AlreadySorted_NoChange()
    {
        // Arrange — already sorted
        var events = new List<Event>
        {
            MakeEvent(1, "First",  new DateTime(2026, 1, 1)),
            MakeEvent(2, "Second", new DateTime(2026, 2, 1)),
            MakeEvent(3, "Third",  new DateTime(2026, 3, 1)),
        };

        // Act
        EventSearchAlgorithms.InsertionSortByDate(events);

        // Assert — order unchanged
        Assert.Equal(new DateTime(2026, 1, 1), events[0].EventDate);
        Assert.Equal(new DateTime(2026, 2, 1), events[1].EventDate);
        Assert.Equal(new DateTime(2026, 3, 1), events[2].EventDate);
    }

    // ── Test 18 ──────────────────────────────────────────────────────────
    [Fact]
    public void InsertionSortByDate_SingleItem_ReturnsSingleItem()
    {
        // Arrange
        var events = new List<Event>
        {
            MakeEvent(1, "Solo", new DateTime(2026, 4, 1))
        };

        // Act — must not throw
        EventSearchAlgorithms.InsertionSortByDate(events);

        // Assert
        Assert.Single(events);
        Assert.Equal(new DateTime(2026, 4, 1), events[0].EventDate);
    }

    // ── Test 19 ──────────────────────────────────────────────────────────
    [Fact]
    public void InsertionSortByDate_EmptyList_ReturnsEmpty()
    {
        // Arrange
        var events = new List<Event>();

        // Act — must not throw
        EventSearchAlgorithms.InsertionSortByDate(events);

        // Assert
        Assert.Empty(events);
    }

    // ════════════════════════════════════════════════════════════════════
    // BinarySearchByDate — Tests 20-24
    // ════════════════════════════════════════════════════════════════════

    // ── Test 20 ──────────────────────────────────────────────────────────
    [Fact]
    public void BinarySearchByDate_MatchExists_ReturnsCorrectEvent()
    {
        // Arrange — sorted list, one event on target date
        var target = new DateTime(2026, 5, 10);
        var events = new List<Event>
        {
            MakeEvent(1, "Early",  new DateTime(2026, 3, 1)),
            MakeEvent(2, "Middle", target),
            MakeEvent(3, "Late",   new DateTime(2026, 7, 1)),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        // Assert
        Assert.Single(results);
        Assert.Equal("Middle", results[0].Name);
    }

    // ── Test 21 ──────────────────────────────────────────────────────────
    [Fact]
    public void BinarySearchByDate_MultipleEventsSameDate_WalkOutReturnsAll()
    {
        // Arrange — two events share the same date (the binary-search "walk-out" demo)
        var sharedDate = new DateTime(2026, 8, 12);
        var events = new List<Event>
        {
            MakeEvent(1, "Career Fair", sharedDate),
            MakeEvent(2, "Game Night",  sharedDate),
            MakeEvent(3, "Solo Later",  new DateTime(2026, 9, 1)),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, sharedDate);

        // Assert — walk-out must return BOTH events on the shared date
        Assert.Equal(2, results.Count);
        Assert.Contains(results, e => e.Name == "Career Fair");
        Assert.Contains(results, e => e.Name == "Game Night");
    }

    // ── Test 22 ──────────────────────────────────────────────────────────
    [Fact]
    public void BinarySearchByDate_NoMatch_ReturnsEmptyList()
    {
        // Arrange
        var events = new List<Event>
        {
            MakeEvent(1, "A", new DateTime(2026, 1, 1)),
            MakeEvent(2, "B", new DateTime(2026, 2, 1)),
            MakeEvent(3, "C", new DateTime(2026, 3, 1)),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(
            events, new DateTime(2026, 6, 15));

        // Assert — empty, no exception
        Assert.Empty(results);
    }

    // ── Test 23 ──────────────────────────────────────────────────────────
    [Fact]
    public void BinarySearchByDate_FirstElement_Found()
    {
        // Arrange — target is at index 0
        var target = new DateTime(2026, 1, 1);
        var events = new List<Event>
        {
            MakeEvent(1, "First",  target),
            MakeEvent(2, "Second", new DateTime(2026, 2, 1)),
            MakeEvent(3, "Third",  new DateTime(2026, 3, 1)),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        // Assert
        Assert.Single(results);
        Assert.Equal("First", results[0].Name);
    }

    // ── Test 24 ──────────────────────────────────────────────────────────
    [Fact]
    public void BinarySearchByDate_LastElement_Found()
    {
        // Arrange — target is at the last index
        var target = new DateTime(2026, 12, 31);
        var events = new List<Event>
        {
            MakeEvent(1, "First",  new DateTime(2026, 1, 1)),
            MakeEvent(2, "Second", new DateTime(2026, 6, 1)),
            MakeEvent(3, "Last",   target),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.BinarySearchByDate(events, target);

        // Assert
        Assert.Single(results);
        Assert.Equal("Last", results[0].Name);
    }

    // ════════════════════════════════════════════════════════════════════
    // LinearKeywordSearch — Tests 25-27
    // ════════════════════════════════════════════════════════════════════

    // ── Test 25 ──────────────────────────────────────────────────────────
    [Fact]
    public void LinearKeywordSearch_CaseInsensitiveMatch_ReturnsCorrectEvents()
    {
        // Arrange — stored name is uppercase, keyword is lowercase
        var events = new List<Event>
        {
            MakeEvent(1, "HACKATHON KICKOFF", new DateTime(2026, 5, 1)),
            MakeEvent(2, "Career Fair",        new DateTime(2026, 5, 2)),
        };

        // Act — keyword in a different case
        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "hackathon");

        // Assert
        Assert.Single(results);
        Assert.Equal("HACKATHON KICKOFF", results[0].Name);
    }

    // ── Test 26 ──────────────────────────────────────────────────────────
    [Fact]
    public void LinearKeywordSearch_MatchesInDescription_ReturnsEvent()
    {
        // Arrange — keyword is only in Description, not in Name
        var events = new List<Event>
        {
            MakeEvent(1, "Spring Social", new DateTime(2026, 4, 1),
                      description: "A networking event for engineering students"),
            MakeEvent(2, "Game Night", new DateTime(2026, 4, 2),
                      description: "Board games and fun"),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "networking");

        // Assert
        Assert.Single(results);
        Assert.Equal("Spring Social", results[0].Name);
    }

    // ── Test 27 ──────────────────────────────────────────────────────────
    [Fact]
    public void LinearKeywordSearch_NoMatch_ReturnsEmptyList()
    {
        // Arrange
        var events = new List<Event>
        {
            MakeEvent(1, "Tech Talk", new DateTime(2026, 5, 1), description: "A tech talk"),
            MakeEvent(2, "Game Night", new DateTime(2026, 5, 2), description: "Board games"),
        };

        // Act
        List<Event> results = EventSearchAlgorithms.LinearKeywordSearch(events, "zzznomatch");

        // Assert
        Assert.Empty(results);
    }
}