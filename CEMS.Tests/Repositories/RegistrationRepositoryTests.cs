using CEMS.Web.Data;
using CEMS.Web.Data.Repositories;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CEMS.Tests.Repositories;

public class RegistrationRepositoryTests
{
    private static ApplicationDbContext MakeContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<Admin> SeedAdminAsync(ApplicationDbContext context)
    {
        var admin = new Admin("Test Admin", "admin-regtest@cems.local", "hashedpw");
        context.Admins.Add(admin);
        await context.SaveChangesAsync();
        return admin;
    }

    private static async Task<Participant> SeedParticipantAsync(ApplicationDbContext context, string name = "Test Participant")
    {
        var p = new Participant(name, $"{name.Replace(" ", "").ToLower()}@cems.local", "hashedpw", "1234567890");
        context.Participants.Add(p);
        await context.SaveChangesAsync();
        return p;
    }

    private static async Task<Event> SeedEventAsync(ApplicationDbContext context, int adminId)
    {
        var ev = new Event("Test Event", "desc", DateTime.Today.AddDays(7),
            TimeSpan.FromHours(9), TimeSpan.FromHours(11), 10, adminId, true, 5);
        context.Events.Add(ev);
        await context.SaveChangesAsync();
        return ev;
    }

    [Fact]
    public async Task GetActiveRegistrationAsync_ReturnsOnlyActive()
    {
        using var context = MakeContext();
        var admin = await SeedAdminAsync(context);
        var participant = await SeedParticipantAsync(context);
        var ev = await SeedEventAsync(context, admin.Id);

        context.Registrations.Add(new Registration(participant.Id, ev.Id, RegistrationStatus.Confirmed));
        context.Registrations.Add(new Registration(participant.Id + 100, ev.Id, RegistrationStatus.Cancelled));
        await context.SaveChangesAsync();

        var repo = new RegistrationRepository(context);

        var active = await repo.GetActiveRegistrationAsync(participant.Id, ev.Id);
        Assert.NotNull(active);
        Assert.Equal(RegistrationStatus.Confirmed, active!.Status);
    }

    [Fact]
    public async Task CountByStatusAsync_ReturnsCorrectCount()
    {
        using var context = MakeContext();
        var admin = await SeedAdminAsync(context);
        var p1 = await SeedParticipantAsync(context, "P1");
        var p2 = await SeedParticipantAsync(context, "P2");
        var ev = await SeedEventAsync(context, admin.Id);

        context.Registrations.AddRange(
            new Registration(p1.Id, ev.Id, RegistrationStatus.Confirmed),
            new Registration(p2.Id, ev.Id, RegistrationStatus.Waitlisted));

        await context.SaveChangesAsync();

        var repo = new RegistrationRepository(context);

        Assert.Equal(1, await repo.CountByStatusAsync(ev.Id, RegistrationStatus.Confirmed));
        Assert.Equal(1, await repo.CountByStatusAsync(ev.Id, RegistrationStatus.Waitlisted));
        Assert.Equal(0, await repo.CountByStatusAsync(ev.Id, RegistrationStatus.Cancelled));
    }

    [Fact]
    public async Task GetWaitlistedOrderedAsync_ReturnsInDateOrder()
    {
        using var context = MakeContext();
        var admin = await SeedAdminAsync(context);
        var p1 = await SeedParticipantAsync(context, "First");
        var p2 = await SeedParticipantAsync(context, "Second");
        var ev = await SeedEventAsync(context, admin.Id);

        var reg1 = new Registration(p1.Id, ev.Id, RegistrationStatus.Waitlisted);
        typeof(Registration).GetProperty("RegistrationDate")!.SetValue(reg1, new DateTime(2026, 1, 1));

        var reg2 = new Registration(p2.Id, ev.Id, RegistrationStatus.Waitlisted);
        typeof(Registration).GetProperty("RegistrationDate")!.SetValue(reg2, new DateTime(2026, 1, 2));

        context.Registrations.AddRange(reg1, reg2);
        await context.SaveChangesAsync();

        var repo = new RegistrationRepository(context);

        var result = await repo.GetWaitlistedOrderedAsync(ev.Id);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].RegistrationDate < result[1].RegistrationDate);
    }

    [Fact]
    public async Task GetAllForEventAsync_ReturnsAllStatuses()
    {
        using var context = MakeContext();
        var admin = await SeedAdminAsync(context);
        var p1 = await SeedParticipantAsync(context, "Confirmed");
        var p2 = await SeedParticipantAsync(context, "Waitlisted");
        var p3 = await SeedParticipantAsync(context, "Cancelled");
        var ev = await SeedEventAsync(context, admin.Id);

        context.Registrations.AddRange(
            new Registration(p1.Id, ev.Id, RegistrationStatus.Confirmed),
            new Registration(p2.Id, ev.Id, RegistrationStatus.Waitlisted),
            new Registration(p3.Id, ev.Id, RegistrationStatus.Cancelled));

        await context.SaveChangesAsync();

        var repo = new RegistrationRepository(context);

        var all = await repo.GetAllForEventAsync(ev.Id);

        Assert.Equal(3, all.Count);
        Assert.Contains(all, r => r.Status == RegistrationStatus.Confirmed);
        Assert.Contains(all, r => r.Status == RegistrationStatus.Waitlisted);
        Assert.Contains(all, r => r.Status == RegistrationStatus.Cancelled);
    }

    [Fact]
    public async Task AddAsync_PersistsRegistration()
    {
        using var context = MakeContext();
        var admin = await SeedAdminAsync(context);
        var participant = await SeedParticipantAsync(context);
        var ev = await SeedEventAsync(context, admin.Id);

        var repo = new RegistrationRepository(context);

        var reg = new Registration(participant.Id, ev.Id, RegistrationStatus.Confirmed);
        await repo.AddAsync(reg);

        var saved = await context.Registrations.FindAsync(reg.Id);
        Assert.NotNull(saved);
        Assert.Equal(RegistrationStatus.Confirmed, saved!.Status);
    }
}