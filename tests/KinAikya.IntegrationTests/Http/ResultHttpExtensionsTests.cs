using FluentAssertions;
using KinAikya.Api.Http;
using KinAikya.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace KinAikya.IntegrationTests.Http;

public class ResultHttpExtensionsTests
{
    [Fact]
    public void Invalid_maps_to_a_400_validation_problem_with_the_field_errors()
    {
        var result = Result.Invalid<string>(new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is taken.", "Name is reserved."],
            ["Members"] = ["At least one member is required."],
        });

        var http = result.ToHttp();

        var problem = http.Should().BeOfType<ProblemHttpResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var details = problem.ProblemDetails.Should().BeOfType<HttpValidationProblemDetails>().Subject;
        details.Errors.Should().BeEquivalentTo(new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is taken.", "Name is reserved."],
            ["Members"] = ["At least one member is required."],
        });
    }

    [Fact]
    public void Invalid_with_a_single_field_error_names_that_field()
    {
        var http = Result.Invalid<string>("Name", "Name is taken.").ToHttp();

        var details = http.Should().BeOfType<ProblemHttpResult>().Subject
            .ProblemDetails.Should().BeOfType<HttpValidationProblemDetails>().Subject;
        details.Errors.Should().ContainKey("Name").WhoseValue.Should().Equal("Name is taken.");
    }

    [Fact]
    public void Invalid_without_any_field_error_is_a_bug()
    {
        var act = () => Result.Invalid<string>(new Dictionary<string, string[]>());

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Conflict_still_maps_to_a_409_problem_with_the_message()
    {
        var http = Result.Conflict<string>("You already belong to a family.").ToHttp();

        var problem = http.Should().BeOfType<ProblemHttpResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        problem.ProblemDetails.Detail.Should().Be("You already belong to a family.");
    }
}
