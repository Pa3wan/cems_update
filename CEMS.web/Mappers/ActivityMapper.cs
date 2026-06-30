using CEMS.Web.Models.Domain;
using CEMS.Web.Models.ViewModels;

namespace CEMS.Web.Mappers;

public static class ActivityMapper
{
    public static ActivityViewModel ToViewModel(Activity activity)
    {
        return new ActivityViewModel
        {
            Id = activity.Id,
            Name = activity.Name,
            Description = activity.Description
        };
    }

    public static Activity ToDomain(ActivityViewModel vm)
    {
        return new Activity(vm.Type, vm.Name, vm.Description);
    }

    public static void ApplyToExisting(ActivityViewModel vm, Activity activity)
    {
        activity.UpdateDetails(vm.Type, vm.Name, vm.Description);
    }
}