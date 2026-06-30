using Bunit;
using CEMS.web.Components.Events;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CEMS.Tests.Components;

/// <summary>
/// bUnit tests for EventList.razor — PRD Section 12.
/// EventList fetches its own data via IEventService.FilterEventsAsync inside
/// OnInitializedAsync (no [Parameter] list of events), so IEventService is mocked
/// and bUnit's built-in fake NavigationManager is used automatically.
/// </summary>
public class EventListTests : BunitContext
{
    // ── Helper ────────────────────────────────────────────────────────────

    private Mock<IEventService> RegisterMockEventService(List<Event> eventsToReturn)
    {
        var mock = new Mock<IEventService>();

        // FilterEventsAsync is what OnInitializedAsync calls when there's no "q" query param
        mock.Setup(s => s.FilterEventsAsync(It.IsAny<EventFilterViewModel>()))
            .ReturnsAsync(eventsToReturn);

        Services.AddSingleton(mock.Object);
        return mock;
    }

    private static Event MakeEvent(int id, string name, int capacity = 10)
    {
        var ev = new Event(
            name: name,
            description: "desc",
            eventDate: DateTime.Today.AddDays(5),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: capacity,
            organizerId: 1,
            allowWaitlist: false,
            waitlistCapacity: null);

        typeof(Event).GetProperty("Id")!.SetValue(ev, id);
        return ev;
    }

    // ── Test 57 ──────────────────────────────────────────────────────────
    [Fact]
    public void NoEventsMatchFilter_ShowsEmptyState()
    {
        // Arrange — service returns an empty list
        RegisterMockEventService(new List<Event>());

        // Act
        var cut = Render<EventList>();

        // Assert — empty-state message renders
        var emptyState = cut.Find("div.empty-state");
        Assert.Contains("No events found", emptyState.TextContent);
    }

    // ── Test 58 ──────────────────────────────────────────────────────────
    [Fact]
    public void WithEvents_ShowsEventCards()
    {
        // Arrange — service returns two events
        var events = new List<Event>
        {
            MakeEvent(1, "Tech Talk"),
            MakeEvent(2, "Career Fair")
        };
        RegisterMockEventService(events);

        // Act
        var cut = Render<EventList>();

        // Assert — two event cards rendered, no empty-state message
        var cards = cut.FindAll("div.event-card");
        Assert.Equal(2, cards.Count);
        Assert.Contains("Tech Talk", cut.Markup);
        Assert.Contains("Career Fair", cut.Markup);
        Assert.Empty(cut.FindAll("div.empty-state"));
    }
}