using FluentAssertions;
using FluentValidation.TestHelper;
using KinAikya.Application.Features.Families;

namespace KinAikya.UnitTests.Families;

public class CreateFamilyValidatorTests
{
    private readonly CreateFamilyValidator _validator = new();

    [Theory]
    [InlineData("Sharma Family")]
    [InlineData("A")]
    public void Valid_name_passes(string name)
    {
        _validator.TestValidate(new CreateFamilyRequest(name)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Name_of_exactly_100_characters_passes()
    {
        _validator.TestValidate(new CreateFamilyRequest(new string('a', 100))).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Length_is_checked_after_trimming()
    {
        var name = "  " + new string('a', 100) + "  "; // 104 raw, 100 trimmed

        _validator.TestValidate(new CreateFamilyRequest(name)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_or_blank_name_fails(string? name)
    {
        var result = _validator.TestValidate(new CreateFamilyRequest(name!));

        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Family name is required.");
    }

    [Fact]
    public void Name_of_101_characters_fails()
    {
        var result = _validator.TestValidate(new CreateFamilyRequest(new string('a', 101)));

        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Family name must be at most 100 characters.");
        result.Errors.Should().ContainSingle();
    }

    [Fact]
    public void Name_still_over_100_characters_after_trimming_fails()
    {
        var name = "  " + new string('a', 101) + "  "; // 105 raw, 101 trimmed

        var result = _validator.TestValidate(new CreateFamilyRequest(name));

        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Family name must be at most 100 characters.");
        result.Errors.Should().ContainSingle();
    }
}
