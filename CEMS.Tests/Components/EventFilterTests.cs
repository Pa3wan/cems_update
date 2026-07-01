using Bunit;
using CEMS.web.Components.Events;
using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;
using CEMS.Web.Data.Repositories.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CEMS.Tests.Components;

public class EventFilterTests : BunitContext
{
    private Mock<IVenueRepository> RegisterMockRepositories()
    {
        var venueRepo = new Mock<IVenueRepository>();
        var activityRepo = new Mock<IActivityRepository>();

        venueRepo.Setup(r => r.GetAllAsync())
                 .ReturnsAsync(new List<Venue>
                 {
                     new("Main Hall", "Address 1", 200),
                     new("Seminar Room", "Address 2", 30)
                 });

        activityRepo.Setup(r => r.GetAllAsync())
                    .ReturnsAsync(new List<Activity>
                    {
                        new("AI Workshop", "Workshop", "AI desc"),
                        new("Quiz Night", "Game", "Quiz desc")
                    });

        Services.AddSingleton(venueRepo.Object);
        Services.AddSingleton(activityRepo.Object);

        return venueRepo;
    }

    [Fact]
    public void EventFilter_RendersAllFilterControls()
    {
        RegisterMockRepositories();

        var cut = Render<EventFilter>();

        // Keyword input exists
        var keywordInput = cut.Find("input[type='text']");
        Assert.Contains("Search", keywordInput.GetAttribute("placeholder") ?? "");

        // Date From input exists
        var dateInputs = cut.FindAll("input[type='date']");
        Assert.True(dateInputs.Count >= 2); // DateFrom + DateTo

        // Venue dropdown exists
        var selects = cut.FindAll("select");
        Assert.True(selects.Count >= 2); // Venue + Activity

        // "All Venues" default option exists
        Assert.Contains("All Venues", cut.Markup);

        // "All Activities" default option exists
        Assert.Contains("All Activities", cut.Markup);
    }

    [Fact]
    public void EventFilter_RendersVenueOptions()
    {
        RegisterMockRepositories();

        var cut = Render<EventFilter>();

        Assert.Contains("Main Hall", cut.Markup);
        Assert.Contains("Seminar Room", cut.Markup);
    }

    [Fact]
    public void EventFilter_ClearFiltersButton_Exists()
    {
        RegisterMockRepositories();

        var cut = Render<EventFilter>();

        var clearBtn = cut.Find("button");
        Assert.Contains("Clear", clearBtn.TextContent);
    }
}