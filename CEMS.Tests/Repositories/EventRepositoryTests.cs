using CEMS.Web.Data;
using CEMS.Web.Data.Repositories;
using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CEMS.Tests.Repositories;

/// <summary>
/// Tests for EventRepository against a real EF Core InMemory provider — PRD Section 12.
/// No mocks: we want to verify actual EF query behaviour (Include, FirstOrDefault, etc.),
/// not just that a method was called. Each test gets its own uniquely-named InMemory
/// database so tests never interfere with one another, and your real SQLite file
/// (cems.db) is never touched.
/// </summary>
public class EventRepositoryTests
{
    // ── Helper ────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a fresh in-memory ApplicationDbContext with a unique database name
    /// per test (Guid-based) so no state leaks between tests.
    /// </summary>
    private static ApplicationDbContext MakeContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static Event MakeEvent(
        string name = "Test Event",
        int capacity = 10,
        int organizerId = 1,
        DateTime? eventDate = null)
    {
        return new Event(
            name: name,
            description: "desc",
            eventDate: eventDate ?? DateTime.Today.AddDays(7),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: capacity,
            organizerId: organizerId,
            allowWaitlist: false,
            waitlistCapacity: null);
    }

    /// <summary>
    /// Seeds an Admin so Event.OrganizerId has a valid FK target
    /// (EventRepository.GetAllWithDetailsAsync/GetByIdWithDetailsAsync both Include Organizer).
    /// </summary>
    private static async Task<Admin> SeedAdminAsync(ApplicationDbContext context)
    {
        var admin = new Admin("Test Admin", "admin-test@cems.local", "hashedpassword");
        context.Admins.Add(admin);
        await context.SaveChangesAsync();
        return admin;
    }

    // ── Test 40 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetAllAsync_ReturnsAllSeededEvents()
    {
        // Arrange
        using var context = MakeContext();
        Admin admin = await SeedAdminAsync(context);

        context.Events.Add(MakeEvent(name: "Event A", organizerId: admin.Id));
        context.Events.Add(MakeEvent(name: "Event B", organizerId: admin.Id));
        context.Events.Add(MakeEvent(name: "Event C", organizerId: admin.Id));
        await context.SaveChangesAsync();

        var repo = new EventRepository(context);

        // Act
        List<Event> results = await repo.GetAllWithDetailsAsync();

        // Assert
        Assert.Equal(3, results.Count);
        Assert.Contains(results, e => e.Name == "Event A");
        Assert.Contains(results, e => e.Name == "Event B");
        Assert.Contains(results, e => e.Name == "Event C");
    }

    // ── Test 41 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetByIdAsync_NonExistentId_ReturnsNull()
    {
        // Arrange
        using var context = MakeContext();
        var repo = new EventRepository(context);

        // Act — no events seeded at all, query a random id
        Event? result = await repo.GetByIdWithDetailsAsync(999);

        // Assert — null, no exception
        Assert.Null(result);
    }

    // ── Test 42 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task AddAsync_PersistsNewEvent()
    {
        // Arrange
        using var context = MakeContext();
        Admin admin = await SeedAdminAsync(context);
        var repo = new EventRepository(context);

        Event newEvent = MakeEvent(name: "Brand New Event", capacity: 25, organizerId: admin.Id);

        // Act
        Event added = await repo.AddAsync(newEvent);

        // Assert — re-query to confirm persistence (not just the in-memory return value)
        Event? fetched = await repo.GetByIdWithDetailsAsync(added.Id);

        Assert.NotNull(fetched);
        Assert.Equal("Brand New Event", fetched!.Name);
        Assert.Equal(25, fetched.Capacity);
    }

    // ── Test 43 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task UpdateAsync_PersistsChanges()
    {
        // Arrange
        using var context = MakeContext();
        Admin admin = await SeedAdminAsync(context);
        var repo = new EventRepository(context);

        Event ev = MakeEvent(name: "Original Name", organizerId: admin.Id);
        Event added = await repo.AddAsync(ev);

        // Act — mutate the persisted entity directly via its public update method,
        // then call UpdateAsync (matches how EventService.UpdateEventAsync works)
        var vm = new CEMS.Web.Models.ViewModels.EventViewModel
        {
            Id = added.Id,
            Name = "Updated Name",
            Description = added.Description,
            EventDate = added.EventDate,
            StartTime = added.StartTime,
            EndTime = added.EndTime,
            Capacity = added.Capacity,
            OrganizerId = added.OrganizerId,
            AllowWaitlist = added.AllowWaitlist,
            WaitlistCapacity = added.WaitlistCapacity
        };

        CEMS.Web.Mappers.EventMapper.ApplyToExisting(vm, added);
        await repo.UpdateAsync(added);

        // Assert — re-query to confirm persistence
        Event? fetched = await repo.GetByIdWithDetailsAsync(added.Id);

        Assert.NotNull(fetched);
        Assert.Equal("Updated Name", fetched!.Name);
    }

    // ── Test 44 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task DeleteAsync_RemovesEvent()
    {
        // Arrange
        using var context = MakeContext();
        Admin admin = await SeedAdminAsync(context);
        var repo = new EventRepository(context);

        Event ev = MakeEvent(name: "To Be Deleted", organizerId: admin.Id);
        Event added = await repo.AddAsync(ev);

        // Act
        await repo.DeleteAsync(added.Id);

        // Assert — re-query returns null
        Event? fetched = await repo.GetByIdWithDetailsAsync(added.Id);
        Assert.Null(fetched);
    }

    // ── Test 45 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task ExistsAsync_ExistingId_ReturnsTrue()
    {
        // Arrange
        using var context = MakeContext();
        Admin admin = await SeedAdminAsync(context);
        var repo = new EventRepository(context);

        Event ev = MakeEvent(name: "Exists Check", organizerId: admin.Id);
        Event added = await repo.AddAsync(ev);

        // Act
        bool exists = await repo.ExistsAsync(added.Id);

        // Assert
        Assert.True(exists);
    }
}