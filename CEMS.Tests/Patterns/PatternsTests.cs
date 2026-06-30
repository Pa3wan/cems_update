using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Events;
using CEMS.Web.Services.Facades;
using CEMS.Web.Services.Factories;
using CEMS.Web.Services.Interfaces;
using CEMS.Web.Services.Observers;
using CEMS.Web.Services.Stores;
using Moq;
using Xunit;

namespace CEMS.Tests.Patterns;

/// <summary>
/// Tests for the Factory, Facade, and Observer patterns — PRD Section 8
/// (Design Patterns, 20% of rubric). These three patterns previously had
/// zero test coverage even though they're named rubric requirements.
/// </summary>
public class PatternsTests
{
    // ════════════════════════════════════════════════════════════════════
    // UserFactory — Tests 59-61
    // ════════════════════════════════════════════════════════════════════

    // ── Test 59 ──────────────────────────────────────────────────────────
    [Fact]
    public void CreateUser_RoleAdmin_ReturnsAdminInstance()
    {
        // Arrange
        var factory = new UserFactory();

        // Act
        AppUser result = factory.CreateUser(
            fullName: "Test Admin",
            email: "admin-test@cems.local",
            plainTextPassword: "PlainTextPass1!",
            role: UserRole.Admin);

        // Assert — correct concrete type and fields
        Assert.IsType<Admin>(result);
        Assert.Equal("Test Admin", result.FullName);
        Assert.Equal("admin-test@cems.local", result.Email);

        // Password must be hashed, never stored as plaintext
        Assert.NotEqual("PlainTextPass1!", result.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("PlainTextPass1!", result.PasswordHash));
    }

    // ── Test 60 ──────────────────────────────────────────────────────────
    [Fact]
    public void CreateUser_RoleUser_ReturnsParticipantInstance()
    {
        // Arrange
        var factory = new UserFactory();

        // Act
        AppUser result = factory.CreateUser(
            fullName: "Test Participant",
            email: "participant-test@cems.local",
            plainTextPassword: "PlainTextPass2!",
            role: UserRole.User,
            phoneNumber: "01234567890");

        // Assert
        Assert.IsType<Participant>(result);
        Assert.Equal("Test Participant", result.FullName);
        Assert.Equal("participant-test@cems.local", result.Email);

        var participant = (Participant)result;
        Assert.Equal("01234567890", participant.PhoneNumber);
    }

    // ── Test 61 ──────────────────────────────────────────────────────────
    [Fact]
    public void CreateUser_InvalidRole_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var factory = new UserFactory();
        var invalidRole = (UserRole)999; // not a defined enum value

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            factory.CreateUser("Name", "email@cems.local", "Pass1!", invalidRole));
    }

    // ════════════════════════════════════════════════════════════════════
    // EventDetailsFacade — Tests 62-64
    // ════════════════════════════════════════════════════════════════════

    // ── Test 62 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetEventDetails_EventNotFound_ReturnsNull()
    {
        // Arrange
        var eventService = new Mock<IEventService>();
        var registrationService = new Mock<IRegistrationService>();

        eventService.Setup(s => s.GetEventByIdAsync(99))
                    .ReturnsAsync((Event?)null);

        var facade = new EventDetailsFacade(eventService.Object, registrationService.Object);

        // Act
        EventDetailsViewModel? result = await facade.GetEventDetailsAsync(eventId: 99, participantId: null);

        // Assert — null, no exception thrown
        Assert.Null(result);
    }

    // ── Test 63 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetEventDetails_AggregatesCountsCorrectly()
    {
        // Arrange
        var eventService = new Mock<IEventService>();
        var registrationService = new Mock<IRegistrationService>();

        Event ev = new Event(
            name: "Facade Test Event",
            description: "desc",
            eventDate: DateTime.Today.AddDays(5),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: 20,
            organizerId: 1,
            allowWaitlist: true,
            waitlistCapacity: 5);
        typeof(Event).GetProperty("Id")!.SetValue(ev, 1);

        eventService.Setup(s => s.GetEventByIdAsync(1))
                    .ReturnsAsync(ev);

        registrationService.Setup(s => s.GetConfirmedCountAsync(1))
                            .ReturnsAsync(7);

        registrationService.Setup(s => s.GetWaitlistedCountAsync(1))
                            .ReturnsAsync(2);

        var facade = new EventDetailsFacade(eventService.Object, registrationService.Object);

        // Act — no participant, so we only check the aggregated counts
        EventDetailsViewModel? result = await facade.GetEventDetailsAsync(eventId: 1, participantId: null);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(7, result!.ConfirmedCount);
        Assert.Equal(2, result.WaitlistedCount);
        Assert.Equal("Facade Test Event", result.Event.Name);
        Assert.Null(result.CurrentParticipantRegistration);
    }

    // ── Test 64 ──────────────────────────────────────────────────────────
    [Fact]
    public async Task GetEventDetails_ParticipantHasRegistration_PopulatesCurrentRegistration()
    {
        // Arrange
        var eventService = new Mock<IEventService>();
        var registrationService = new Mock<IRegistrationService>();

        Event ev = new Event(
            name: "Registered Event",
            description: "desc",
            eventDate: DateTime.Today.AddDays(5),
            startTime: TimeSpan.FromHours(9),
            endTime: TimeSpan.FromHours(11),
            capacity: 10,
            organizerId: 1,
            allowWaitlist: true,
            waitlistCapacity: 5);
        typeof(Event).GetProperty("Id")!.SetValue(ev, 1);

        eventService.Setup(s => s.GetEventByIdAsync(1))
                    .ReturnsAsync(ev);

        registrationService.Setup(s => s.GetConfirmedCountAsync(1))
                            .ReturnsAsync(3);

        registrationService.Setup(s => s.GetWaitlistedCountAsync(1))
                            .ReturnsAsync(0);

        // Participant 5 has a Confirmed registration for event 1
        var matchingReg = new Registration(participantId: 5, eventId: 1, status: RegistrationStatus.Confirmed);
        typeof(Registration).GetProperty("Id")!.SetValue(matchingReg, 100);

        // Also give them an unrelated registration for a different event, to prove
        // the facade picks the CORRECT one via FirstOrDefault(r => r.EventId == eventId)
        var unrelatedReg = new Registration(participantId: 5, eventId: 2, status: RegistrationStatus.Waitlisted);
        typeof(Registration).GetProperty("Id")!.SetValue(unrelatedReg, 101);

        registrationService.Setup(s => s.GetByParticipantIdAsync(5))
                            .ReturnsAsync(new List<Registration> { unrelatedReg, matchingReg });

        var facade = new EventDetailsFacade(eventService.Object, registrationService.Object);

        // Act
        EventDetailsViewModel? result = await facade.GetEventDetailsAsync(eventId: 1, participantId: 5);

        // Assert — correctly picked the registration matching THIS event
        Assert.NotNull(result);
        Assert.NotNull(result!.CurrentParticipantRegistration);
        Assert.Equal(1, result.CurrentParticipantRegistration!.EventId);
        Assert.Equal(RegistrationStatus.Confirmed, result.CurrentParticipantRegistration.Status);
    }

    // ════════════════════════════════════════════════════════════════════
    // Observer pattern — Tests 65-66
    // ════════════════════════════════════════════════════════════════════

    // ── Test 65 ──────────────────────────────────────────────────────────
    [Fact]
    public void NotificationObserver_OnConfirmed_AddsCorrectMessageToStore()
    {
        // Arrange
        var store = new Mock<INotificationStore>();
        var observer = new NotificationObserver(store.Object);

        Registration reg = new Registration(participantId: 10, eventId: 1, status: RegistrationStatus.Confirmed);
        typeof(Registration).GetProperty("Id")!.SetValue(reg, 1);

        var args = new RegistrationStatusChangedEventArgs(
            reg,
            RegistrationStatus.Waitlisted,
            RegistrationStatus.Confirmed,
            participantName: "Test Participant",
            eventName: "Spring Social");

        // Act — call the observer directly, as the C# event system would
        observer.OnRegistrationStatusChanged(sender: null, e: args);

        // Assert — store.Add was called with a Notification for the correct participant
        // containing the event name and acknowledging the confirmation
        store.Verify(s => s.Add(It.Is<Notification>(n =>
            n.ParticipantId == 10 &&
            n.Message.Contains("Spring Social") &&
            n.Message.Contains("confirmed", StringComparison.OrdinalIgnoreCase)
        )), Times.Once);
    }

    // ── Test 66 ──────────────────────────────────────────────────────────
    [Fact]
    public void RegistrationAuditObserver_OnStatusChange_AddsAuditEntryWithCorrectDetail()
    {
        // Arrange
        var store = new Mock<IAuditLogStore>();
        var observer = new RegistrationAuditObserver(store.Object);

        Registration reg = new Registration(participantId: 20, eventId: 2, status: RegistrationStatus.Cancelled);
        typeof(Registration).GetProperty("Id")!.SetValue(reg, 42);

        var args = new RegistrationStatusChangedEventArgs(
            reg,
            RegistrationStatus.Confirmed,
            RegistrationStatus.Cancelled,
            participantName: "Jane Doe",
            eventName: "Hackathon Kickoff");

        // Act
        observer.OnRegistrationStatusChanged(sender: null, e: args);

        // Assert — audit entry's action is "OldStatus → NewStatus", detail mentions
        // participant name and the registration's Id
        store.Verify(s => s.Add(It.Is<AuditLogEntry>(entry =>
            entry.Action.Contains("Confirmed") &&
            entry.Action.Contains("Cancelled") &&
            entry.Detail.Contains("Jane Doe") &&
            entry.Detail.Contains("42")
        )), Times.Once);
    }
}