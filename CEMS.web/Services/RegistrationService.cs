using System.Collections.Concurrent;
using CEMS.Web.Data.Repositories.Interfaces;
using CEMS.Web.Exceptions;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.Domain.Enums;
using CEMS.Web.Services.Events;
using CEMS.Web.Services.Interfaces;
using CEMS.Web.Services.Observers;
using Microsoft.EntityFrameworkCore;

namespace CEMS.Web.Services;

public class RegistrationService : IRegistrationService
{
    private readonly IRegistrationRepository _regRepo;
    private readonly IEventRepository _eventRepo;

    private static readonly ConcurrentDictionary<int, SemaphoreSlim> _eventLocks = new();

    public RegistrationService(
        IRegistrationRepository regRepo,
        IEventRepository eventRepo,
        IEnumerable<IRegistrationObserver> observers)
    {
        _regRepo = regRepo;
        _eventRepo = eventRepo;

        foreach (var observer in observers)
            RegistrationStatusChanged += observer.OnRegistrationStatusChanged;
    }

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

    public async Task<Registration> RegisterAsync(int participantId, int eventId)
    {
        if (participantId <= 0)
            throw new ArgumentException("Participant ID must be a positive integer.", nameof(participantId));
        if (eventId <= 0)
            throw new ArgumentException("Event ID must be a positive integer.", nameof(eventId));

        var gate = _eventLocks.GetOrAdd(eventId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();

        try
        {
            Registration? existing =
                await _regRepo.GetActiveRegistrationAsync(participantId, eventId);

            if (existing != null)
                throw new DuplicateRegistrationException(
                    $"Participant {participantId} already has an active registration for event {eventId}.");

            Event ev = await _eventRepo.GetByIdWithDetailsAsync(eventId)
                ?? throw new NotFoundException($"Event {eventId} not found.");

            int confirmedCount =
                await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Confirmed);

            Registration reg;

            if (confirmedCount < ev.Capacity)
            {
                reg = new Registration(participantId, eventId, RegistrationStatus.Confirmed);
                await _regRepo.AddAsync(reg);
                RaiseStatusChanged(reg, RegistrationStatus.Confirmed, RegistrationStatus.Confirmed);
            }
            else if (ev.AllowWaitlist)
            {
                int waitlistedCount =
                    await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Waitlisted);

                if (waitlistedCount >= ev.WaitlistCapacity)
                    throw new WaitlistFullException(
                        $"Event {eventId} waitlist is full ({ev.WaitlistCapacity} slots).");

                reg = new Registration(participantId, eventId, RegistrationStatus.Waitlisted);
                await _regRepo.AddAsync(reg);
                RaiseStatusChanged(reg, RegistrationStatus.Waitlisted, RegistrationStatus.Waitlisted);
            }
            else
            {
                throw new EventFullException(
                    $"Event {eventId} is full and does not allow waitlisting.");
            }

            return reg;
        }
        catch (DbUpdateException ex)
        {
            throw new NotFoundException(
                "Could not save registration — the event or participant may no longer exist.", ex);
        }
        catch
        {
            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task CancelAsync(int registrationId)
    {
        Registration reg = await _regRepo.GetByIdAsync(registrationId)
            ?? throw new NotFoundException($"Registration {registrationId} not found.");

        RegistrationStatus oldStatus = reg.Status;

        reg.SetStatus(RegistrationStatus.Cancelled);
        await _regRepo.UpdateAsync(reg);

        RaiseStatusChanged(reg, oldStatus, RegistrationStatus.Cancelled);

        if (oldStatus == RegistrationStatus.Confirmed)
        {
            List<Registration> waitlisted =
                await _regRepo.GetWaitlistedOrderedAsync(reg.EventId);

            Queue<Registration> waitlistQueue = new Queue<Registration>(waitlisted);

            if (waitlistQueue.Count > 0)
            {
                Registration promoted = waitlistQueue.Dequeue();
                RegistrationStatus beforePromotion = promoted.Status;
                promoted.SetStatus(RegistrationStatus.Confirmed);
                await _regRepo.UpdateAsync(promoted);
                RaiseStatusChanged(promoted, beforePromotion, RegistrationStatus.Confirmed);
            }
        }
    }

    public async Task PromoteFromWaitlistAsync(int registrationId)
    {
        Registration reg = await _regRepo.GetByIdAsync(registrationId)
            ?? throw new NotFoundException($"Registration {registrationId} not found.");

        if (reg.Status != RegistrationStatus.Waitlisted)
            throw new InvalidOperationException("Only waitlisted registrations can be manually promoted.");

        RegistrationStatus oldStatus = reg.Status;
        reg.SetStatus(RegistrationStatus.Confirmed);
        await _regRepo.UpdateAsync(reg);
        RaiseStatusChanged(reg, oldStatus, RegistrationStatus.Confirmed);
    }

    public async Task<List<Registration>> GetWaitlistForEventAsync(int eventId)
    {
        return await _regRepo.GetWaitlistedOrderedAsync(eventId);
    }

    public async Task<List<Registration>> GetAllRegistrationsForEventAsync(int eventId)
    {
        return await _regRepo.GetAllForEventAsync(eventId);
    }

    public async Task<List<Registration>> GetByParticipantIdAsync(int participantId)
        => await _regRepo.GetByParticipantIdAsync(participantId);

    public async Task<int> GetConfirmedCountAsync(int eventId)
        => await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Confirmed);

    public async Task<int> GetWaitlistedCountAsync(int eventId)
        => await _regRepo.CountByStatusAsync(eventId, RegistrationStatus.Waitlisted);
}