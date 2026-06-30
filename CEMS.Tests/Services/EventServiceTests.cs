using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Exceptions;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services;
using Moq;
using Xunit;

namespace CEMS.Tests.Services;

/// <summary>
/// Tests for EventService — PRD Sections 8.2, 8.3, and 9.
/// Covers: date validation on CreateEvent, LinkedList agenda reorder (MoveUp/MoveDown),
/// and GetEventAgenda returning activities in SequenceOrder.
/// </summary>
public class EventServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────

    private static Activity MakeActivity(int id, string name)
    {
        var a = new Activity(name, "Workshop", "desc");
        typeof(Activity)
            .GetProperty("Id")!
            .SetValue(a, id);
        return a;
    }

    private static Event MakeEventWithActivities(int eventId, List<(Activity activity, int order)> activities)
    {
        var ev = new Event(
            name: "Test Event",
            description: "desc",
            eventDate: DateTime.Today.AddDays(7),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: 10,
            organizerId: 1,
            allowWaitlist: false,
            waitlistCapacity: null);

        typeof(Event)
            .GetProperty("Id")!
            .SetValue(ev, eventId);

        foreach (var (activity, order) in activities)
        {
            var ea = new EventActivity(eventId, activity.Id, order);
            // Wire the Activity navigation property so the service can read ea.Activity
            typeof(EventActivity)
                .GetProperty("Activity")!
                .SetValue(ea, activity);
            ev.EventActivities.Add(ea);
        }

        return ev;
    }

    private static EventService MakeService(
        Mock<IEventRepository> eventRepo,
        Mock<IActivityRepository>? activityRepo = null)
    {
        activityRepo ??= new Mock<IActivityRepository>();
        return new EventService(eventRepo.Object, activityRepo.Object);
    }

    // ════════════════════════════════════════════════════════════════════
    // CreateEvent date validation — Tests 28-30
    // ════════════════════════════════════════════════════════════════════

    // ── Test 28 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task CreateEvent_PastDate_ThrowsInvalidEventDateException()
    {
        // Arrange
        var eventRepo = new Mock<IEventRepository>();
        var svc = MakeService(eventRepo);

        var vm = new EventViewModel
        {
            Name = "Past Event",
            Description = "desc",
            EventDate = DateTime.Today.AddDays(-1), // yesterday
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(11),
            Capacity = 10,
            OrganizerId = 1,
            SelectedVenueIds = new List<int>(),
            SelectedActivityIds = new List<int>()
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidEventDateException>(
            () => svc.CreateEventAsync(vm));

        // AddAsync must never be called when validation fails
        eventRepo.Verify(r => r.AddAsync(It.IsAny<Event>()), Times.Never);
    }

    // ── Test 29 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task CreateEvent_TodayDate_ThrowsInvalidEventDateException()
    {
        // Arrange — today is not a future date (PRD: date must be strictly in the future)
        var eventRepo = new Mock<IEventRepository>();
        var svc = MakeService(eventRepo);

        var vm = new EventViewModel
        {
            Name = "Today Event",
            Description = "desc",
            EventDate = DateTime.Today, // today → still invalid
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(11),
            Capacity = 10,
            OrganizerId = 1,
            SelectedVenueIds = new List<int>(),
            SelectedActivityIds = new List<int>()
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidEventDateException>(
            () => svc.CreateEventAsync(vm));
    }

    // ── Test 30 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task CreateEvent_FutureDate_Succeeds()
    {
        // Arrange
        var eventRepo = new Mock<IEventRepository>();

        eventRepo.Setup(r => r.AddAsync(It.IsAny<Event>()))
                 .ReturnsAsync((Event e) => e);

        eventRepo.Setup(r => r.UpdateAsync(It.IsAny<Event>()))
                 .Returns(Task.CompletedTask);

        var svc = MakeService(eventRepo);

        var vm = new EventViewModel
        {
            Name = "Future Event",
            Description = "desc",
            EventDate = DateTime.Today.AddDays(10), // future → valid
            StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(11),
            Capacity = 20,
            OrganizerId = 1,
            SelectedVenueIds = new List<int>(),
            SelectedActivityIds = new List<int>()
        };

        // Act — must not throw
        await svc.CreateEventAsync(vm);

        // Assert — AddAsync called exactly once
        eventRepo.Verify(r => r.AddAsync(It.IsAny<Event>()), Times.Once);
    }

    // ════════════════════════════════════════════════════════════════════
    // LinkedList agenda reorder — Tests 31-32
    // ════════════════════════════════════════════════════════════════════

    // ── Test 31 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task MoveActivity_Up_ReordersAgendaCorrectly()
    {
        // Arrange — three activities in order: A(1), B(2), C(3)
        // Moving B up should produce: B(1), A(2), C(3)
        var actA = MakeActivity(1, "Activity A");
        var actB = MakeActivity(2, "Activity B");
        var actC = MakeActivity(3, "Activity C");

        var eventRepo = new Mock<IEventRepository>();

        Event ev = MakeEventWithActivities(1, new List<(Activity, int)>
        {
            (actA, 1),
            (actB, 2),
            (actC, 3)
        });

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(ev);

        eventRepo.Setup(r => r.UpdateAsync(It.IsAny<Event>()))
                 .Returns(Task.CompletedTask);

        var svc = MakeService(eventRepo);

        // Act — move Activity B (id=2) up
        await svc.MoveActivityUpAsync(eventId: 1, activityId: 2);

        // Assert — SequenceOrders after move
        var orders = ev.EventActivities
            .OrderBy(ea => ea.SequenceOrder)
            .Select(ea => ea.ActivityId)
            .ToList();

        // B should now be first, A second, C third
        Assert.Equal(2, orders[0]); // B
        Assert.Equal(1, orders[1]); // A
        Assert.Equal(3, orders[2]); // C

        eventRepo.Verify(r => r.UpdateAsync(It.IsAny<Event>()), Times.Once);
    }

    // ── Test 32 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task MoveActivity_Down_ReordersAgendaCorrectly()
    {
        // Arrange — three activities: A(1), B(2), C(3)
        // Moving B down should produce: A(1), C(2), B(3)
        var actA = MakeActivity(1, "Activity A");
        var actB = MakeActivity(2, "Activity B");
        var actC = MakeActivity(3, "Activity C");

        var eventRepo = new Mock<IEventRepository>();

        Event ev = MakeEventWithActivities(1, new List<(Activity, int)>
        {
            (actA, 1),
            (actB, 2),
            (actC, 3)
        });

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(ev);

        eventRepo.Setup(r => r.UpdateAsync(It.IsAny<Event>()))
                 .Returns(Task.CompletedTask);

        var svc = MakeService(eventRepo);

        // Act — move Activity B (id=2) down
        await svc.MoveActivityDownAsync(eventId: 1, activityId: 2);

        // Assert
        var orders = ev.EventActivities
            .OrderBy(ea => ea.SequenceOrder)
            .Select(ea => ea.ActivityId)
            .ToList();

        // A should be first, C second, B third
        Assert.Equal(1, orders[0]); // A
        Assert.Equal(3, orders[1]); // C
        Assert.Equal(2, orders[2]); // B

        eventRepo.Verify(r => r.UpdateAsync(It.IsAny<Event>()), Times.Once);
    }

    // ── Test 33 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetEventAgenda_ReturnsActivitiesInSequenceOrder()
    {
        // Arrange — activities stored out of order, service must return them sorted
        var actA = MakeActivity(1, "First Activity");
        var actB = MakeActivity(2, "Second Activity");
        var actC = MakeActivity(3, "Third Activity");

        var eventRepo = new Mock<IEventRepository>();

        // Deliberately add in reverse order — service must sort by SequenceOrder
        Event ev = MakeEventWithActivities(1, new List<(Activity, int)>
        {
            (actC, 3),
            (actA, 1),
            (actB, 2)
        });

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(ev);

        var svc = MakeService(eventRepo);

        // Act
        LinkedList<Activity> agenda = await svc.GetEventAgendaAsync(eventId: 1);

        // Assert — LinkedList must be in SequenceOrder (1, 2, 3)
        var asList = agenda.ToList();
        Assert.Equal(3, asList.Count);
        Assert.Equal("First Activity", asList[0].Name);
        Assert.Equal("Second Activity", asList[1].Name);
        Assert.Equal("Third Activity", asList[2].Name);
    }
}