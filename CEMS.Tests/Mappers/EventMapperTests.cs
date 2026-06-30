using CEMS.Web.Mappers;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using Xunit;

namespace CEMS.Tests.Mappers;

/// <summary>
/// Tests for EventMapper — PRD Section 4/12.
/// ToViewModel: Domain -> ViewModel field-by-field check.
/// ToDomain round-trip: Domain -> ViewModel -> Domain, confirming no data loss.
/// No mocks needed — pure mapping logic with no dependencies.
/// </summary>
public class EventMapperTests
{
    // ── Helper ────────────────────────────────────────────────────────────

    private static Event MakeFullyPopulatedEvent()
    {
        var admin = new Admin("Organizer Name", "organizer@cems.local", "hashedpw");
        typeof(Admin).GetProperty("Id")!.SetValue(admin, 7);

        var ev = new Event(
            name: "Fully Populated Event",
            description: "A complete description.",
            eventDate: new DateTime(2026, 9, 15),
            startTime: TimeSpan.FromHours(10),
            endTime: TimeSpan.FromHours(14),
            capacity: 30,
            organizerId: 7,
            allowWaitlist: true,
            waitlistCapacity: 8);

        typeof(Event).GetProperty("Id")!.SetValue(ev, 1);

        // Wire the Organizer navigation property so OrganizerName maps correctly
        typeof(Event).GetProperty("Organizer")!.SetValue(ev, admin);

        return ev;
    }

    // ── Test 51 ──────────────────────────────────────────────────────────
    [Fact]
    public void ToViewModel_MapsAllFieldsCorrectly()
    {
        // Arrange
        Event ev = MakeFullyPopulatedEvent();

        // Act
        EventViewModel vm = EventMapper.ToViewModel(ev);

        // Assert — every scalar field matches, including AllowWaitlist/WaitlistCapacity
        Assert.Equal(ev.Id, vm.Id);
        Assert.Equal(ev.Name, vm.Name);
        Assert.Equal(ev.Description, vm.Description);
        Assert.Equal(ev.EventDate, vm.EventDate);
        Assert.Equal(ev.StartTime, vm.StartTime);
        Assert.Equal(ev.EndTime, vm.EndTime);
        Assert.Equal(ev.Capacity, vm.Capacity);
        Assert.Equal(ev.AllowWaitlist, vm.AllowWaitlist);
        Assert.Equal(ev.WaitlistCapacity, vm.WaitlistCapacity);
        Assert.Equal(ev.OrganizerId, vm.OrganizerId);
        Assert.Equal("Organizer Name", vm.OrganizerName);
    }

    // ── Test 52 ──────────────────────────────────────────────────────────
    [Fact]
    public void ToDomain_RoundTrip_PreservesData()
    {
        // Arrange — start from a ViewModel (simulates data posted from a form)
        var originalVm = new EventViewModel
        {
            Name = "Round Trip Event",
            Description = "Round trip description.",
            EventDate = new DateTime(2026, 11, 1),
            StartTime = TimeSpan.FromHours(8),
            EndTime = TimeSpan.FromHours(16),
            Capacity = 40,
            AllowWaitlist = true,
            WaitlistCapacity = 12,
            OrganizerId = 3,
            SelectedVenueIds = new List<int>(),
            SelectedActivityIds = new List<int>()
        };

        // Act — Domain -> ViewModel -> Domain
        Event domainEvent = EventMapper.ToDomain(originalVm);
        EventViewModel roundTrippedVm = EventMapper.ToViewModel(domainEvent);

        // Assert — final ViewModel matches the original on every field the mapper owns
        Assert.Equal(originalVm.Name, roundTrippedVm.Name);
        Assert.Equal(originalVm.Description, roundTrippedVm.Description);
        Assert.Equal(originalVm.EventDate, roundTrippedVm.EventDate);
        Assert.Equal(originalVm.StartTime, roundTrippedVm.StartTime);
        Assert.Equal(originalVm.EndTime, roundTrippedVm.EndTime);
        Assert.Equal(originalVm.Capacity, roundTrippedVm.Capacity);
        Assert.Equal(originalVm.AllowWaitlist, roundTrippedVm.AllowWaitlist);
        Assert.Equal(originalVm.WaitlistCapacity, roundTrippedVm.WaitlistCapacity);
        Assert.Equal(originalVm.OrganizerId, roundTrippedVm.OrganizerId);
    }
}