using CEMS.Web.Mappers;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using Xunit;

namespace CEMS.Tests.Mappers;

public class VenueMapperTests
{
    [Fact]
    public void ToViewModel_MapsAllFields()
    {
        var venue = new Venue("Main Hall", "123 Campus Road", 200);
        typeof(Venue).GetProperty("Id")!.SetValue(venue, 1);

        VenueViewModel vm = VenueMapper.ToViewModel(venue);

        Assert.Equal(1, vm.Id);
        Assert.Equal("Main Hall", vm.Name);
        Assert.Equal("123 Campus Road", vm.Address);
        Assert.Equal(200, vm.Capacity);
    }

    [Fact]
    public void ToDomain_CreatesVenueFromViewModel()
    {
        var vm = new VenueViewModel
        {
            Name = "Seminar Room",
            Address = "Block B",
            Capacity = 30
        };

        Venue domain = VenueMapper.ToDomain(vm);

        Assert.Equal("Seminar Room", domain.Name);
        Assert.Equal("Block B", domain.Address);
        Assert.Equal(30, domain.Capacity);
    }

    [Fact]
    public void ApplyToExisting_UpdatesVenueFields()
    {
        var venue = new Venue("Old Name", "Old Address", 50);
        typeof(Venue).GetProperty("Id")!.SetValue(venue, 1);

        var vm = new VenueViewModel
        {
            Id = 1,
            Name = "New Name",
            Address = "New Address",
            Capacity = 100
        };

        VenueMapper.ApplyToExisting(vm, venue);

        Assert.Equal("New Name", venue.Name);
        Assert.Equal("New Address", venue.Address);
        Assert.Equal(100, venue.Capacity);
    }
}