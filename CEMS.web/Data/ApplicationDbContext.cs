using CEMS.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Participant> Participants => Set<Participant>();

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<EventVenue> EventVenues => Set<EventVenue>();
    public DbSet<EventActivity> EventActivities => Set<EventActivity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- TPH: Person -> AppUser -> Admin/Participant, one "Users" table ----
        modelBuilder.Entity<AppUser>()
            .ToTable("Users")
            .HasDiscriminator<string>("UserType")
            .HasValue<Admin>("Admin")
            .HasValue<Participant>("Participant");

        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);

        modelBuilder.Entity<AppUser>()
            .Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(150);

        // ---- Admin (1) -> (M) Event ----
        modelBuilder.Entity<Event>()
            .HasOne(e => e.Organizer)
            .WithMany(a => a.OrganizedEvents)
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- Registration: junction Participant <-> Event, with extra data ----
        modelBuilder.Entity<Registration>()
            .HasOne(r => r.Participant)
            .WithMany(p => p.Registrations)
            .HasForeignKey(r => r.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Registration>()
            .HasOne(r => r.Event)
            .WithMany(e => e.Registrations)
            .HasForeignKey(r => r.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // ---- EventVenue: junction Event <-> Venue (composite PK) ----
        modelBuilder.Entity<EventVenue>()
            .HasKey(ev => new { ev.EventId, ev.VenueId });

        modelBuilder.Entity<EventVenue>()
            .HasOne(ev => ev.Event)
            .WithMany(e => e.EventVenues)
            .HasForeignKey(ev => ev.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EventVenue>()
            .HasOne(ev => ev.Venue)
            .WithMany(v => v.EventVenues)
            .HasForeignKey(ev => ev.VenueId)
            .OnDelete(DeleteBehavior.Cascade);

        // ---- EventActivity: junction Event <-> Activity (composite PK, ordered) ----
        modelBuilder.Entity<EventActivity>()
            .HasKey(ea => new { ea.EventId, ea.ActivityId });

        modelBuilder.Entity<EventActivity>()
            .HasOne(ea => ea.Event)
            .WithMany(e => e.EventActivities)
            .HasForeignKey(ea => ea.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EventActivity>()
            .HasOne(ea => ea.Activity)
            .WithMany(a => a.EventActivities)
            .HasForeignKey(ea => ea.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}