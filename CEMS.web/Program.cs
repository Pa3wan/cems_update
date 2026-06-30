using CEMS.web.Components;
using CEMS.Web.Data;
using CEMS.Web.Data.Repositories;
using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Services;
using CEMS.Web.Services.Facades;
using CEMS.Web.Services.Factories;
using CEMS.Web.Services.Interfaces;
using CEMS.Web.Services.Navigation;
using CEMS.Web.Services.Observers;
using CEMS.Web.Services.Stores;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC for the auth slice
builder.Services.AddControllersWithViews();

// Blazor for everything else
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();

// Cookie authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<IParticipantRepository, ParticipantRepository>();
builder.Services.AddScoped<IVenueRepository, VenueRepository>();
builder.Services.AddScoped<IActivityRepository, ActivityRepository>();
builder.Services.AddScoped<IRegistrationRepository, RegistrationRepository>();

// Services
builder.Services.AddScoped<IUserFactory, UserFactory>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

// Observer stores (Singleton)
builder.Services.AddSingleton<IAuditLogStore, AuditLogStore>();
builder.Services.AddSingleton<INotificationStore, NotificationStore>();
builder.Services.AddSingleton<NotificationObserver>();
builder.Services.AddSingleton<RegistrationAuditObserver>();

// Facade + Navigation
builder.Services.AddScoped<IEventDetailsFacade, EventDetailsFacade>();
builder.Services.AddScoped<IBrowseHistoryService, BrowseHistoryService>();

var app = builder.Build();

// Observer middleware — PRD Section 8.5
app.Use(async (context, next) =>
{
    var regService = context.RequestServices
        .GetRequiredService<IRegistrationService>() as RegistrationService;

    if (regService != null)
    {
        var notificationObserver = context.RequestServices
            .GetRequiredService<NotificationObserver>();
        var auditObserver = context.RequestServices
            .GetRequiredService<RegistrationAuditObserver>();

        regService.RegistrationStatusChanged += notificationObserver.OnRegistrationStatusChanged;
        regService.RegistrationStatusChanged += auditObserver.OnRegistrationStatusChanged;
    }

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Correct middleware order — Authentication and Authorization before Antiforgery
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// MVC routes first, then Blazor
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await SeedDataAsync(app);

app.Run();

static async Task SeedDataAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userFactory = scope.ServiceProvider.GetRequiredService<IUserFactory>();

    if (await context.Events.AnyAsync())
        return; // already seeded

    // ---- Admin ----
    var admin = (Admin)userFactory.CreateUser("System Administrator", "admin@cems.local", "Admin123!", UserRole.Admin);
    context.Admins.Add(admin);
    await context.SaveChangesAsync();

    // ---- Participants ----
    var p1 = (Participant)userFactory.CreateUser("Asha Rai", "participant1@cems.local", "Participant123!", UserRole.User, "9800000001");
    var p2 = (Participant)userFactory.CreateUser("Bibek Thapa", "participant2@cems.local", "Participant123!", UserRole.User, "9800000002");
    var p3 = (Participant)userFactory.CreateUser("Choden Sherpa", "participant3@cems.local", "Participant123!", UserRole.User, "9800000003");
    var p4 = (Participant)userFactory.CreateUser("Diya Gurung", "participant4@cems.local", "Participant123!", UserRole.User, "9800000004");
    context.Participants.AddRange(p1, p2, p3, p4);
    await context.SaveChangesAsync();

    // ---- Venues ----
    var mainHall = new Venue("Main Hall", "Kathmandu University Campus, Block A", 200);
    var seminarRoomA = new Venue("Seminar Room A", "Kathmandu University Campus, Block B", 30);
    var outdoorCourt = new Venue("Outdoor Court", "Kathmandu University Campus, Open Grounds", 100);
    var conferenceRoomB = new Venue("Conference Room B", "Kathmandu University Campus, Block C", 50);
    context.Venues.AddRange(mainHall, seminarRoomA, outdoorCourt, conferenceRoomB);
    await context.SaveChangesAsync();

    // ---- Activities ----
    var openingKeynote = new Activity("Opening Keynote", "Talk", "Welcome address and event overview.");
    var aiWorkshop = new Activity("AI Workshop", "Workshop", "Hands-on session on practical AI tools.");
    var quizNight = new Activity("Quiz Night", "Game", "Team-based trivia competition.");
    var careerPanel = new Activity("Career Panel", "Panel", "Industry professionals discuss career paths.");
    var networkingMixer = new Activity("Networking Mixer", "Talk", "Informal networking session for attendees.");
    context.Activities.AddRange(openingKeynote, aiWorkshop, quizNight, careerPanel, networkingMixer);
    await context.SaveChangesAsync();

    // ---- Events ----

    // Scenario 1: confirmed capacity reached, 1 person waitlisted (waitlist not yet full) — promotion demo
    var welcomeMixer = new Event(
        "Welcome Mixer",
        "Kick-off social event for all attendees.",
        DateTime.Today.AddDays(7), new TimeSpan(17, 0, 0), new TimeSpan(19, 0, 0),
        capacity: 2, organizerId: admin.Id, allowWaitlist: true, waitlistCapacity: 3);

    // Scenario 2: full capacity, waitlist disabled — EventFullException demo
    var techTalk = new Event(
        "Tech Talk Series",
        "A focused talk on emerging technology trends.",
        DateTime.Today.AddDays(8), new TimeSpan(14, 0, 0), new TimeSpan(15, 30, 0),
        capacity: 1, organizerId: admin.Id, allowWaitlist: false, waitlistCapacity: 0);

    // Scenario 3: full capacity AND waitlist already full — WaitlistFullException demo
    var hackathonKickoff = new Event(
        "Hackathon Kickoff",
        "Launch event for the 48-hour hackathon.",
        DateTime.Today.AddDays(9), new TimeSpan(9, 0, 0), new TimeSpan(11, 0, 0),
        capacity: 1, organizerId: admin.Id, allowWaitlist: true, waitlistCapacity: 1);

    // Scenario 4: shares EventDate with Game Night below — binary search walk-out demo
    var careerFair = new Event(
        "Career Fair",
        "Meet recruiters and explore internship opportunities.",
        DateTime.Today.AddDays(12), new TimeSpan(10, 0, 0), new TimeSpan(16, 0, 0),
        capacity: 50, organizerId: admin.Id, allowWaitlist: true, waitlistCapacity: 10);

    var gameNight = new Event(
        "Game Night",
        "Casual quiz and games evening.",
        DateTime.Today.AddDays(12), new TimeSpan(18, 0, 0), new TimeSpan(21, 0, 0),
        capacity: 30, organizerId: admin.Id, allowWaitlist: true, waitlistCapacity: 5);

    var closingCeremony = new Event(
        "Closing Ceremony",
        "Final wrap-up event with awards and closing remarks.",
        DateTime.Today.AddDays(20), new TimeSpan(16, 0, 0), new TimeSpan(18, 0, 0),
        capacity: 100, organizerId: admin.Id, allowWaitlist: true, waitlistCapacity: 20);

    context.Events.AddRange(welcomeMixer, techTalk, hackathonKickoff, careerFair, gameNight, closingCeremony);
    await context.SaveChangesAsync();

    // ---- EventVenue links ----
    context.EventVenues.AddRange(
        new EventVenue(welcomeMixer.Id, mainHall.Id),
        new EventVenue(techTalk.Id, seminarRoomA.Id),
        new EventVenue(hackathonKickoff.Id, conferenceRoomB.Id),
        new EventVenue(careerFair.Id, mainHall.Id),
        new EventVenue(careerFair.Id, conferenceRoomB.Id),
        new EventVenue(gameNight.Id, outdoorCourt.Id),
        new EventVenue(closingCeremony.Id, mainHall.Id)
    );

    // ---- EventActivity links (ordered agenda via SequenceOrder) ----
    context.EventActivities.AddRange(
        new EventActivity(welcomeMixer.Id, openingKeynote.Id, 1),
        new EventActivity(welcomeMixer.Id, networkingMixer.Id, 2),

        new EventActivity(techTalk.Id, aiWorkshop.Id, 1),

        new EventActivity(hackathonKickoff.Id, openingKeynote.Id, 1),
        new EventActivity(hackathonKickoff.Id, aiWorkshop.Id, 2),

        new EventActivity(careerFair.Id, careerPanel.Id, 1),
        new EventActivity(careerFair.Id, networkingMixer.Id, 2),

        new EventActivity(gameNight.Id, quizNight.Id, 1),

        new EventActivity(closingCeremony.Id, careerPanel.Id, 1),
        new EventActivity(closingCeremony.Id, networkingMixer.Id, 2)
    );

    await context.SaveChangesAsync();

    // ---- Registrations (pre-populated states for demo scenarios) ----
    context.Registrations.AddRange(
        // Scenario 1: Welcome Mixer — capacity 2, confirmed full, 1 waitlisted
        new Registration(p1.Id, welcomeMixer.Id, RegistrationStatus.Confirmed),
        new Registration(p2.Id, welcomeMixer.Id, RegistrationStatus.Confirmed),
        new Registration(p3.Id, welcomeMixer.Id, RegistrationStatus.Waitlisted),

        // Scenario 2: Tech Talk Series — capacity 1, confirmed full, no waitlist allowed
        new Registration(p4.Id, techTalk.Id, RegistrationStatus.Confirmed),

        // Scenario 3: Hackathon Kickoff — capacity 1 confirmed full, waitlist capacity 1 also full
        new Registration(p1.Id, hackathonKickoff.Id, RegistrationStatus.Confirmed),
        new Registration(p2.Id, hackathonKickoff.Id, RegistrationStatus.Waitlisted),

        // A couple of normal confirmed registrations elsewhere, for variety
        new Registration(p3.Id, careerFair.Id, RegistrationStatus.Confirmed),
        new Registration(p4.Id, gameNight.Id, RegistrationStatus.Confirmed)
    );

    await context.SaveChangesAsync();
}