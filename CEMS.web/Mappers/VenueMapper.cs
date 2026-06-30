using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Mappers;

public static class VenueMapper
{
    public static VenueViewModel ToViewModel(Venue venue)
    {
        return new VenueViewModel
        {
            Id = venue.Id,
            Name = venue.Name,
            Address = venue.Address,
            Capacity = venue.Capacity
        };
    }

    public static Venue ToDomain(VenueViewModel vm)
    {
        return new Venue(vm.Name, vm.Address, vm.Capacity)
        {
            // Id is 0 for new, EF sets it on insert; for updates the repository
            // fetches the tracked entity and applies changes via UpdateDetails().
        };
    }

    public static void ApplyToExisting(VenueViewModel vm, Venue venue)
    {
        venue.UpdateDetails(vm.Name, vm.Address, vm.Capacity);
    }
}