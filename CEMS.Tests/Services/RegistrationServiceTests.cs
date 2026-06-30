using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Exceptions;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Services;
using CEMS.Web.Services.Events;
using Moq;
using Xunit;

namespace CEMS.Tests.Services;

/// <summary>
/// Tests for RegistrationService — covers PRD Sections 8.1, 8.5, and 9.
///
/// IMPORTANT — static semaphore note:
/// RegistrationService._lock is a static SemaphoreSlim(1,1). It persists across
/// test instances within the same test run. Every test that exercises RegisterAsync
/// or CancelAsync must complete (or throw) so the finally-block releases the permit.
/// No test may leave the semaphore held, or every subsequent test will deadlock.
/// </summary>
public class RegistrationServiceTests
{
    // ── Shared helpers ────────────────────────────────────────────────────

    private static Event MakeEvent(
        int id = 1,
        int capacity = 10,
        bool allowWaitlist = true,
        int waitlistCapacity = 5)
    {
        var ev = new Event(
            name: "Test Event",
            description: "desc",
            eventDate: DateTime.Today.AddDays(7),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: capacity,
            organizerId: 1,
            allowWaitlist: allowWaitlist,
            waitlistCapacity: waitlistCapacity);

        typeof(Event)
            .GetProperty("Id")!
            .SetValue(ev, id);

        return ev;
    }

    private static Registration MakeRegistration(
        int id,
        int participantId,
        int eventId,
        RegistrationStatus status)
    {
        var reg = new Registration(participantId, eventId, status);
        typeof(Registration)
            .GetProperty("Id")!
            .SetValue(reg, id);
        return reg;
    }

    private static RegistrationService MakeService(
        Mock<IRegistrationRepository> regRepo,
        Mock<IEventRepository> eventRepo)
        => new RegistrationService(regRepo.Object, eventRepo.Object);

    // ── Test 1 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_ValidParticipant_Succeeds()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 10));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(5); // 5 < 10 → seat available

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Confirmed, result.Status);
        regRepo.Verify(r => r.AddAsync(It.Is<Registration>(
            reg => reg.Status == RegistrationStatus.Confirmed)), Times.Once);
    }

    // ── Test 2 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_EventFull_AddsToWaitlist()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 2, allowWaitlist: true, waitlistCapacity: 5));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(2); // confirmed full

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Waitlisted))
               .ReturnsAsync(1); // waitlist has room

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Waitlisted, result.Status);
        regRepo.Verify(r => r.AddAsync(It.Is<Registration>(
            reg => reg.Status == RegistrationStatus.Waitlisted)), Times.Once);
    }

    // ── Test 3 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_EventFullWaitlistDisabled_ThrowsEventFullException()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 2, allowWaitlist: false));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(2); // full

        var svc = MakeService(regRepo, eventRepo);

        await Assert.ThrowsAsync<EventFullException>(
            () => svc.RegisterAsync(participantId: 1, eventId: 1));
    }

    // ── Test 4 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_WaitlistAlsoFull_ThrowsWaitlistFullException()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 2, allowWaitlist: true, waitlistCapacity: 3));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(2); // confirmed full

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Waitlisted))
               .ReturnsAsync(3); // waitlist full (3 >= 3)

        var svc = MakeService(regRepo, eventRepo);

        await Assert.ThrowsAsync<WaitlistFullException>(
            () => svc.RegisterAsync(participantId: 1, eventId: 1));
    }

    // ── Test 5 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_DuplicateRegistration_ThrowsException()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        Registration existing = MakeRegistration(
            id: 99, participantId: 1, eventId: 1, status: RegistrationStatus.Confirmed);

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync(existing);

        var svc = MakeService(regRepo, eventRepo);

        await Assert.ThrowsAsync<DuplicateRegistrationException>(
            () => svc.RegisterAsync(participantId: 1, eventId: 1));
    }

    // ── Test 6 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_AfterPreviousCancellation_Succeeds()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        // null = no active registration (cancelled ones are excluded by the repo query)
        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 10));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(0);

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Confirmed, result.Status);
    }

    // ── Test 7 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_ExactCapacity_LastSeatConfirmed()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 5));

        // 4 confirmed, capacity 5 → this is the last seat
        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(4);

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Confirmed, result.Status);
    }

    // ── Test 8 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_ExactWaitlistCapacity_LastWaitlistSpot()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 2, allowWaitlist: true, waitlistCapacity: 3));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(2); // confirmed full

        // 2 waitlisted, capacity 3 → last waitlist spot (2 < 3)
        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Waitlisted))
               .ReturnsAsync(2);

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Waitlisted, result.Status);
    }

    // ── Test 9 ───────────────────────────────────────────────────────────
    [Fact]
    public async Task Register_SemaphoreReleased_AfterException()
    {
        // If finally does NOT release the semaphore, the second call deadlocks.
        // A successful second call proves the semaphore was released.
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(It.IsAny<int>(), It.IsAny<int>()))
               .ReturnsAsync((Registration?)null);

        var callCount = 0;
        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(() =>
                 {
                     callCount++;
                     return callCount == 1 ? null : MakeEvent(capacity: 10);
                 });

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(0);

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        // First call: event not found → NotFoundException
        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.RegisterAsync(participantId: 1, eventId: 1));

        // Second call: should succeed (semaphore was released in finally)
        Registration result = await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.Equal(RegistrationStatus.Confirmed, result.Status);
    }

    // ── Test 10 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task CancelConfirmedRegistration_PromotesOldestWaitlisted()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        Registration confirmed = MakeRegistration(
            id: 1, participantId: 10, eventId: 1, status: RegistrationStatus.Confirmed);

        Registration waitlisted = MakeRegistration(
            id: 2, participantId: 20, eventId: 1, status: RegistrationStatus.Waitlisted);

        regRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(confirmed);
        regRepo.Setup(r => r.UpdateAsync(It.IsAny<Registration>())).Returns(Task.CompletedTask);
        regRepo.Setup(r => r.GetWaitlistedOrderedAsync(1))
               .ReturnsAsync(new List<Registration> { waitlisted });

        var svc = MakeService(regRepo, eventRepo);

        var firedEvents = new List<RegistrationStatusChangedEventArgs>();
        svc.RegistrationStatusChanged += (_, e) => firedEvents.Add(e);

        await svc.CancelAsync(registrationId: 1);

        // Confirmed registration was cancelled
        Assert.Equal(RegistrationStatus.Cancelled, confirmed.Status);

        // Waitlisted registration was promoted
        Assert.Equal(RegistrationStatus.Confirmed, waitlisted.Status);

        // UpdateAsync called twice: cancel + promote
        regRepo.Verify(r => r.UpdateAsync(It.IsAny<Registration>()), Times.Exactly(2));

        // Two status-change events fired
        Assert.Equal(2, firedEvents.Count);
        Assert.Equal(RegistrationStatus.Cancelled, firedEvents[0].NewStatus);
        Assert.Equal(RegistrationStatus.Confirmed, firedEvents[1].NewStatus);
    }

    // ── Test 11 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task CancelWaitlistedRegistration_DoesNotPromoteAnyone()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        Registration waitlisted = MakeRegistration(
            id: 5, participantId: 30, eventId: 1, status: RegistrationStatus.Waitlisted);

        regRepo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(waitlisted);
        regRepo.Setup(r => r.UpdateAsync(It.IsAny<Registration>())).Returns(Task.CompletedTask);

        var svc = MakeService(regRepo, eventRepo);

        await svc.CancelAsync(registrationId: 5);

        // Only one UpdateAsync call (the cancellation itself — no promotion)
        regRepo.Verify(r => r.UpdateAsync(It.IsAny<Registration>()), Times.Once);

        // GetWaitlistedOrderedAsync never called because no confirmed seat was freed
        regRepo.Verify(r => r.GetWaitlistedOrderedAsync(It.IsAny<int>()), Times.Never);
    }

    // ── Test 12 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task Cancel_NonExistentRegistration_ThrowsNotFoundException()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetByIdAsync(999))
               .ReturnsAsync((Registration?)null);

        var svc = MakeService(regRepo, eventRepo);

        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.CancelAsync(registrationId: 999));
    }

    // ── Test 13 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task RegistrationStatusChanged_Fires_OnRegister()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        regRepo.Setup(r => r.GetActiveRegistrationAsync(1, 1))
               .ReturnsAsync((Registration?)null);

        eventRepo.Setup(r => r.GetByIdWithDetailsAsync(1))
                 .ReturnsAsync(MakeEvent(capacity: 10));

        regRepo.Setup(r => r.CountByStatusAsync(1, RegistrationStatus.Confirmed))
               .ReturnsAsync(0);

        regRepo.Setup(r => r.AddAsync(It.IsAny<Registration>()))
               .ReturnsAsync((Registration r) => r);

        var svc = MakeService(regRepo, eventRepo);

        RegistrationStatusChangedEventArgs? captured = null;
        svc.RegistrationStatusChanged += (_, e) => captured = e;

        await svc.RegisterAsync(participantId: 1, eventId: 1);

        Assert.NotNull(captured);
        Assert.Equal(RegistrationStatus.Confirmed, captured!.NewStatus);
    }

    // ── Test 14 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task RegistrationStatusChanged_Fires_OnCancel()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        Registration confirmed = MakeRegistration(
            id: 10, participantId: 1, eventId: 1, status: RegistrationStatus.Confirmed);

        regRepo.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(confirmed);
        regRepo.Setup(r => r.UpdateAsync(It.IsAny<Registration>())).Returns(Task.CompletedTask);
        regRepo.Setup(r => r.GetWaitlistedOrderedAsync(1))
               .ReturnsAsync(new List<Registration>());

        var svc = MakeService(regRepo, eventRepo);

        RegistrationStatusChangedEventArgs? captured = null;
        svc.RegistrationStatusChanged += (_, e) => captured = e;

        await svc.CancelAsync(registrationId: 10);

        Assert.NotNull(captured);
        Assert.Equal(RegistrationStatus.Cancelled, captured!.NewStatus);
        Assert.Equal(RegistrationStatus.Confirmed, captured.OldStatus);
    }

    // ── Test 15 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task RegistrationStatusChanged_Fires_OnPromotion()
    {
        var regRepo = new Mock<IRegistrationRepository>();
        var eventRepo = new Mock<IEventRepository>();

        Registration confirmed = MakeRegistration(
            id: 1, participantId: 10, eventId: 1, status: RegistrationStatus.Confirmed);

        Registration waitlisted = MakeRegistration(
            id: 2, participantId: 20, eventId: 1, status: RegistrationStatus.Waitlisted);

        regRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(confirmed);
        regRepo.Setup(r => r.UpdateAsync(It.IsAny<Registration>())).Returns(Task.CompletedTask);
        regRepo.Setup(r => r.GetWaitlistedOrderedAsync(1))
               .ReturnsAsync(new List<Registration> { waitlisted });

        var svc = MakeService(regRepo, eventRepo);

        var firedEvents = new List<RegistrationStatusChangedEventArgs>();
        svc.RegistrationStatusChanged += (_, e) => firedEvents.Add(e);

        await svc.CancelAsync(registrationId: 1);

        // Two events: cancel then promotion
        Assert.Equal(2, firedEvents.Count);

        Assert.Equal(RegistrationStatus.Confirmed, firedEvents[0].OldStatus);
        Assert.Equal(RegistrationStatus.Cancelled, firedEvents[0].NewStatus);

        Assert.Equal(RegistrationStatus.Waitlisted, firedEvents[1].OldStatus);
        Assert.Equal(RegistrationStatus.Confirmed, firedEvents[1].NewStatus);
    }
}