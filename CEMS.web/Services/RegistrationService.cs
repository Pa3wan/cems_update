using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Exceptions;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Services.Events;
using CEMS.Web.Services.Interfaces;

namespace CEMS.Web.Services;

/// <summary>
/// RegistrationService — PRD Sections 8.1, 8.5, and 9.
///
/// Section 8.1 — Queue[Registration] waitlist:
///   Register:  Confirmed if capacity free, else Waitlisted if waitlist free, else throws.
///   Cancel:    Frees a Confirmed seat → dequeues oldest Waitlisted → promotes to Confirmed.
///
/// Section 8.5 — Observer hook:
///   Raises RegistrationStatusChanged (a real C# event + EventHandler[T]) after every
///   status change so NotificationObserver and RegistrationAuditObserver can react.
///
/// Section 9 — Exception handling:
///   SemaphoreSlim(1,1) guards RegisterAsync so two simultaneous requests for the last
///   seat cannot both see "capacity free" and both confirm — one will waitlist/throw.
///   try-catch-finally ensures the semaphore is always released.
/// </summary>
public class RegistrationService : IRegistrationService
{
    private readonly IRegistrationRepository _regRepo;
    private readonly IEventRepository _eventRepo;

    // Section 9 — one permit: only one thread at a time runs the capacity-check + insert
    private static readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

    public RegistrationService(
        IRegistrationRepository regRepo,
        IEventRepository eventRepo)
    {
        _regRepo = regRepo;
        _eventRepo = eventRepo;
    }

    // ── Section 8.5 — Observer event ──────────────────────────────────────
    /// <summary>
    /// Raised after every registration status change.
    /// NotificationObserver and RegistrationAuditObserver subscribe to this in Program.cs.
    /// </summary>
    public event EventHandler<RegistrationStatusChangedEventArgs>? RegistrationStatusChanged;

    private void RaiseStatusChanged(
        Registration reg,
        RegistrationStatus oldStatus,
        RegistrationStatus newStatus)
    {
        string participantName = reg.Participant?.FullName ?? $"Participant #{reg.ParticipantId}";
        string eventName = reg.Event?.Name ?? $"Event #{reg.EventId}";

        RegistrationStatusChanged?.Invoke(this, new RegistrationStatusChangedEventArgs(
            reg, oldStatus, newStatus, participantName, eventName));
    }

    // ── Section 8.1 + Section 9 — Register ───────────────────────────────
    public async Task<Registration> RegisterAsync(int participantId, int eventId)
    {
        // Section 9 — acquire the semaphore before any capacity check
        await _lock.WaitAsync();

        try
        {
            // Step 1 — duplicate check
            Registration? existing =
                await _regRepo.GetActiveRegistrationAsync(participantId, eventId);

            if (existing != null)
                throw new DuplicateRegistrationException(
                    $"Participant {participantId} already has an active registration for event {eventId}.");

            // Step 2 — load event
            Event ev = await _eventRepo.GetByIdWithDetailsAsync(eventId)
                ?? throw new NotFoundException($"Event {eventId} not found.");

            // Step 3 — count current confirmed registrations
            int confirmedCount =
                await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Confirmed);

            Registration reg;

            if (confirmedCount < ev.Capacity)
            {
                // Step 4a — seat available: confirm immediately
                reg = new Registration(participantId, eventId, RegistrationStatus.Confirmed);
                await _regRepo.AddAsync(reg);

                RaiseStatusChanged(reg, RegistrationStatus.Confirmed, RegistrationStatus.Confirmed);
            }
            else if (ev.AllowWaitlist)
            {
                // Step 5a — no confirmed seat, check waitlist capacity
                int waitlistedCount =
                    await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Waitlisted);

                if (waitlistedCount >= ev.WaitlistCapacity)
                    throw new WaitlistFullException(
                        $"Event {eventId} waitlist is full ({ev.WaitlistCapacity} slots).");

                // Step 5b — add to waitlist
                reg = new Registration(participantId, eventId, RegistrationStatus.Waitlisted);
                await _regRepo.AddAsync(reg);

                RaiseStatusChanged(reg, RegistrationStatus.Waitlisted, RegistrationStatus.Waitlisted);
            }
            else
            {
                // Step 6 — full, no waitlist allowed
                throw new EventFullException(
                    $"Event {eventId} is full and does not allow waitlisting.");
            }

            return reg;
        }
        catch (Exception)
        {
            // Re-throw — finally still runs to release the semaphore
            throw;
        }
        finally
        {
            // Section 9 — always release, even if an exception was thrown
            _lock.Release();
        }
    }

    // ── Section 8.1 — Cancel + promote from Queue ────────────────────────
    public async Task CancelAsync(int registrationId)
    {
        Registration reg = await _regRepo.GetByIdAsync(registrationId)
            ?? throw new NotFoundException($"Registration {registrationId} not found.");

        RegistrationStatus oldStatus = reg.Status;

        // Mark the registration cancelled
        reg.SetStatus(RegistrationStatus.Cancelled);
        await _regRepo.UpdateAsync(reg);

        RaiseStatusChanged(reg, oldStatus, RegistrationStatus.Cancelled);

        // Only promote from waitlist if a CONFIRMED seat was freed
        if (oldStatus == RegistrationStatus.Confirmed)
        {
            // Load waitlisted registrations oldest-first → feed into Queue<T> — PRD Section 8.1
            List<Registration> waitlisted =
                await _regRepo.GetWaitlistedOrderedAsync(reg.EventId);

            Queue<Registration> waitlistQueue = new Queue<Registration>(waitlisted);

            if (waitlistQueue.Count > 0)
            {
                // Dequeue the first person in line
                Registration promoted = waitlistQueue.Dequeue();

                RegistrationStatus beforePromotion = promoted.Status;
                promoted.SetStatus(RegistrationStatus.Confirmed);
                await _regRepo.UpdateAsync(promoted);

                // Notify observers of the promotion
                RaiseStatusChanged(promoted, beforePromotion, RegistrationStatus.Confirmed);
            }
        }
    }

    // ── Read helpers (used by Facade + components) ────────────────────────
    public async Task<List<Registration>> GetByParticipantIdAsync(int participantId)
        => await _regRepo.GetByParticipantIdAsync(participantId);

    public async Task<int> GetConfirmedCountAsync(int eventId)
        => await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Confirmed);

    public async Task<int> GetWaitlistedCountAsync(int eventId)
        => await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Waitlisted);
}