using System.ComponentModel.DataAnnotations;
using CEMS.Web.Models.ViewModels;
using Xunit;

namespace CEMS.Tests.Validation;

/// <summary>
/// Tests for Data Annotation validation on EventViewModel and RegisterAccountViewModel.
/// No mocks needed — uses Validator.TryValidateObject directly, the same mechanism
/// ASP.NET Core and Blazor use internally when binding and validating models.
/// </summary>
public class EventViewModelValidationTests
{
    // ── Helper ────────────────────────────────────────────────────────────

    /// <summary>
    /// Runs Data Annotation validation on any object and returns the error list.
    /// validateAllProperties: true ensures [Range], [StringLength] etc. are all checked,
    /// not just [Required].
    /// </summary>
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        var ctx = new ValidationContext(model);
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        return results;
    }

    /// <summary>
    /// Builds a fully valid EventViewModel that passes all validation.
    /// Individual tests override one property at a time to trigger a specific failure.
    /// </summary>
    private static EventViewModel ValidEventViewModel() => new EventViewModel
    {
        Name = "Valid Event Name",
        Description = "A valid description.",
        EventDate = DateTime.Today.AddDays(5),
        StartTime = TimeSpan.FromHours(9),
        EndTime = TimeSpan.FromHours(11),
        Capacity = 50,
        WaitlistCapacity = 10,
        OrganizerId = 1,
        AllowWaitlist = true,
        SelectedVenueIds = new List<int>(),
        SelectedActivityIds = new List<int>()
    };

    // ════════════════════════════════════════════════════════════════════
    // EventViewModel validation — Tests 34-38
    // ════════════════════════════════════════════════════════════════════

    // ── Test 34 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventViewModel_MissingName_FailsRequiredValidation()
    {
        // Arrange — Name left blank
        var vm = ValidEventViewModel();
        vm.Name = string.Empty;

        // Act
        var results = Validate(vm);

        // Assert — at least one error, and it targets the Name field
        Assert.NotEmpty(results);
        Assert.Contains(results, r =>
            r.MemberNames.Contains(nameof(EventViewModel.Name)));
    }

    // ── Test 35 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventViewModel_NegativeCapacity_FailsRangeValidation()
    {
        // Arrange — Capacity below [Range(1, 100000)]
        var vm = ValidEventViewModel();
        vm.Capacity = -1;

        // Act
        var results = Validate(vm);

        // Assert
        Assert.NotEmpty(results);
        Assert.Contains(results, r =>
            r.MemberNames.Contains(nameof(EventViewModel.Capacity)));
    }

    // ── Test 36 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventViewModel_ZeroCapacity_FailsRangeValidation()
    {
        // Arrange — Capacity = 0, also below [Range(1, 100000)]
        var vm = ValidEventViewModel();
        vm.Capacity = 0;

        // Act
        var results = Validate(vm);

        // Assert
        Assert.NotEmpty(results);
        Assert.Contains(results, r =>
            r.MemberNames.Contains(nameof(EventViewModel.Capacity)));
    }

    // ── Test 37 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventViewModel_NameTooLong_FailsStringLengthValidation()
    {
        // Arrange — Name exceeds [StringLength(200)]
        var vm = ValidEventViewModel();
        vm.Name = new string('A', 201); // 201 characters → over the 200 limit

        // Act
        var results = Validate(vm);

        // Assert
        Assert.NotEmpty(results);
        Assert.Contains(results, r =>
            r.MemberNames.Contains(nameof(EventViewModel.Name)));
    }

    // ── Test 38 ──────────────────────────────────────────────────────────
    [Fact]
    public void EventViewModel_ValidData_PassesAllValidation()
    {
        // Arrange — use the fully valid helper unchanged
        var vm = ValidEventViewModel();

        // Act
        var results = Validate(vm);

        // Assert — zero validation errors
        Assert.Empty(results);
    }

    // ════════════════════════════════════════════════════════════════════
    // RegisterAccountViewModel validation — Test 39
    // ════════════════════════════════════════════════════════════════════

    // ── Test 39 ──────────────────────────────────────────────────────────
    [Fact]
    public void RegisterAccountViewModel_MismatchedPasswords_FailsCompareValidation()
    {
        // Arrange — Password and ConfirmPassword differ
        var vm = new RegisterAccountViewModel
        {
            FullName = "Test User",
            Email = "test@cems.local",
            PhoneNumber = "01234567890",
            Password = "SecurePass1!",
            ConfirmPassword = "DifferentPass99!" // mismatch → [Compare] should fail
        };

        // Act
        var results = Validate(vm);

        // Assert — error on ConfirmPassword field
        Assert.NotEmpty(results);
        Assert.Contains(results, r =>
            r.MemberNames.Contains(nameof(RegisterAccountViewModel.ConfirmPassword)));
    }
}