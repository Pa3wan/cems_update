using CEMS.Web.Mappers;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using Xunit;

namespace CEMS.Tests.Mappers;

public class ActivityMapperTests
{
    [Fact]
    public void ToViewModel_MapsAllFieldsIncludingType()
    {
        var activity = new Activity("AI Workshop", "Workshop", "Hands-on AI session");
        typeof(Activity).GetProperty("Id")!.SetValue(activity, 1);

        ActivityViewModel vm = ActivityMapper.ToViewModel(activity);

        Assert.Equal(1, vm.Id);
        Assert.Equal("AI Workshop", vm.Name);
        Assert.Equal("Workshop", vm.Type);
        Assert.Equal("Hands-on AI session", vm.Description);
    }

    [Fact]
    public void ToDomain_CreatesActivityFromViewModel()
    {
        var vm = new ActivityViewModel
        {
            Name = "Quiz Night",
            Type = "Game",
            Description = "Team trivia"
        };

        Activity domain = ActivityMapper.ToDomain(vm);

        Assert.Equal("Quiz Night", domain.Name);
        Assert.Equal("Game", domain.Type);
        Assert.Equal("Team trivia", domain.Description);
    }

    [Fact]
    public void ApplyToExisting_UpdatesActivityFields()
    {
        var activity = new Activity("Old Name", "Old Type", "Old Desc");
        typeof(Activity).GetProperty("Id")!.SetValue(activity, 1);

        var vm = new ActivityViewModel
        {
            Id = 1,
            Name = "New Name",
            Type = "New Type",
            Description = "New Desc"
        };

        ActivityMapper.ApplyToExisting(vm, activity);

        Assert.Equal("New Name", activity.Name);
        Assert.Equal("New Type", activity.Type);
        Assert.Equal("New Desc", activity.Description);
    }
}