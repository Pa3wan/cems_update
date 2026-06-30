using Bunit;
using CEMS.web.Components.Events;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CEMS.Tests.Components;

/// <summary>
/// bUnit tests for EventRegisterButton.razor — PRD Section 12.
/// IRegistrationService is mocked via Moq and registered into ctx.Services,
/// matching the component's @inject IRegistrationService.
/// </summary>
public class EventRegisterButtonTests : BunitContext
{
    // ── Helper ────────────────────────────────────────────────────────────

    private Mock<IRegistrationService> RegisterMockRegistrationService()
    {
        var mock = new Mock<IRegistrationService>();
        Services.AddSingleton(mock.Object);
        return mock;
    }

    // ── Test 53 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventNotFull_ShowsRegisterButton()
    {
        // Arrange — event has free capacity, participant has no existing registration
        RegisterMockRegistrationService();

        // Act
        var cut = Render<EventRegisterButton>(parameters => parameters
            .Add(p => p.EventId, 1)
            .Add(p => p.ParticipantId, 1)
            .Add(p => p.ConfirmedCount, 2)
            .Add(p => p.Capacity, 10)
            .Add(p => p.AllowWaitlist, true)
            .Add(p => p.WaitlistCapacity, 5)
            .Add(p => p.WaitlistedCount, 0)
            .Add(p => p.ExistingRegistration, (RegistrationViewModel?)null));

        // Assert — "Register" button is rendered
        var button = cut.Find("button");
        Assert.Contains("Register", button.TextContent);
    }

    // ── Test 54 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventFull_ShowsFullLabel()
    {
        // Arrange — confirmed count meets capacity, AllowWaitlist is false
        RegisterMockRegistrationService();

        // Act
        var cut = Render<EventRegisterButton>(parameters => parameters
            .Add(p => p.EventId, 1)
            .Add(p => p.ParticipantId, 1)
            .Add(p => p.ConfirmedCount, 10)
            .Add(p => p.Capacity, 10)
            .Add(p => p.AllowWaitlist, false)
            .Add(p => p.WaitlistCapacity, 0)
            .Add(p => p.WaitlistedCount, 0)
            .Add(p => p.ExistingRegistration, (RegistrationViewModel?)null));

        // Assert — "Full" badge rendered, no button present
        var fullBadge = cut.Find("span.badge");
        Assert.Contains("Full", fullBadge.TextContent);
        Assert.Empty(cut.FindAll("button"));
    }

    // ── Test 55 ──────────────────────────────────────────────────────────
    [Fact]
    public void AlreadyConfirmed_ShowsConfirmedBadge()
    {
        // Arrange — participant already has a Confirmed registration for this event
        RegisterMockRegistrationService();

        var existingReg = new RegistrationViewModel
        {
            Id = 1,
            ParticipantId = 1,
            ParticipantName = "Test Participant",
            EventId = 1,
            EventName = "Test Event",
            EventDate = DateTime.Today.AddDays(5),
            Status = RegistrationStatus.Confirmed,
            RegisteredAt = DateTime.Now
        };

        // Act
        var cut = Render<EventRegisterButton>(parameters => parameters
            .Add(p => p.EventId, 1)
            .Add(p => p.ParticipantId, 1)
            .Add(p => p.ConfirmedCount, 5)
            .Add(p => p.Capacity, 10)
            .Add(p => p.AllowWaitlist, true)
            .Add(p => p.WaitlistCapacity, 5)
            .Add(p => p.WaitlistedCount, 0)
            .Add(p => p.ExistingRegistration, existingReg));

        // Assert — "Registered" badge rendered, no button
        var badge = cut.Find("span.badge");
        Assert.Contains("Registered", badge.TextContent);
        Assert.Empty(cut.FindAll("button"));
    }

    // ── Test 56 ──────────────────────────────────────────────────────────
    [Fact]
    public void Click_InvokesRegistrationService()
    {
        // Arrange
        var mockService = RegisterMockRegistrationService();

        mockService
            .Setup(s => s.RegisterAsync(1, 1))
            .ReturnsAsync(new Registration(1, 1, RegistrationStatus.Confirmed));

        var cut = Render<EventRegisterButton>(parameters => parameters
            .Add(p => p.EventId, 1)
            .Add(p => p.ParticipantId, 1)
            .Add(p => p.ConfirmedCount, 2)
            .Add(p => p.Capacity, 10)
            .Add(p => p.AllowWaitlist, true)
            .Add(p => p.WaitlistCapacity, 5)
            .Add(p => p.WaitlistedCount, 0)
            .Add(p => p.ExistingRegistration, (RegistrationViewModel?)null));

        // Act — click the Register button
        cut.Find("button").Click();

        // Assert — RegisterAsync was invoked exactly once with the correct args
        mockService.Verify(s => s.RegisterAsync(1, 1), Times.Once);
    }
}