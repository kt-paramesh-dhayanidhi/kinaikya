using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using KinAikya.Application.Features.Families;
using KinAikya.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.IntegrationTests.Families;

/// <summary>
/// Full HTTP pipeline in the "Testing" environment: dev header authentication, validation filter,
/// service, and a private shared-cache in-memory SQLite database per test.
/// </summary>
public sealed class CreateFamilyEndpointTests : IDisposable
{
    private const string Url = "/api/v1/families";
    private const string UserHeader = "X-User-Id";

    private readonly SqliteConnection _keepAlive;
    private readonly WebApplicationFactory<Program> _factory;

    public CreateFamilyEndpointTests()
    {
        // A named in-memory DB lives as long as one connection to it stays open.
        var connectionString = $"Data Source=file:families-{Guid.NewGuid():N}?mode=memory&cache=shared;Foreign Keys=True";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:Default", connectionString);
        });

        using var scope = _factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KinAikyaDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        _factory.Dispose();
        _keepAlive.Dispose();
    }

    private HttpClient Client(Guid? userId = null)
    {
        var client = _factory.CreateClient();
        if (userId is not null) client.DefaultRequestHeaders.Add(UserHeader, userId.Value.ToString());
        return client;
    }

    private async Task<(int Families, int Members)> RowCounts()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KinAikyaDbContext>();
        return (await db.Families.CountAsync(), await db.FamilyMembers.CountAsync());
    }

    [Fact]
    public async Task AC1_authenticated_user_gets_201_with_themselves_as_only_FamilyAdmin()
    {
        var userId = Guid.NewGuid();

        var response = await Client(userId).PostAsJsonAsync(Url, new { name = "Sharma Family" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().BeNull();
        var body = await response.Content.ReadFromJsonAsync<CreateFamilyResult>();
        body!.Id.Should().NotBeEmpty();
        body.Name.Should().Be("Sharma Family");
        body.CreatedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        var member = body.Members.Should().ContainSingle().Subject;
        member.UserId.Should().Be(userId);
        member.Role.Should().Be("FamilyAdmin");

        (await RowCounts()).Should().Be((1, 1));
    }

    [Fact]
    public async Task AC1_response_uses_camelCase_and_a_utc_timestamp()
    {
        var response = await Client(Guid.NewGuid()).PostAsJsonAsync(Url, new { name = "Sharma Family" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("\"createdAtUtc\"").And.Contain("\"role\":\"FamilyAdmin\"");
        json.Should().MatchRegex("\"createdAtUtc\":\"[^\"]+Z\"");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AC2_blank_name_returns_400_validation_problem_naming_Name(string name)
    {
        var response = await Client(Guid.NewGuid()).PostAsJsonAsync(Url, new { name });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("Name");
        (await RowCounts()).Should().Be((0, 0));
    }

    [Fact]
    public async Task AC2_name_over_100_characters_returns_400()
    {
        var response = await Client(Guid.NewGuid()).PostAsJsonAsync(Url, new { name = new string('a', 101) });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("Name");
        (await RowCounts()).Should().Be((0, 0));
    }

    [Fact]
    public async Task AC2_missing_name_returns_400()
    {
        var response = await Client(Guid.NewGuid()).PostAsJsonAsync(Url, new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await RowCounts()).Should().Be((0, 0));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task AC2_missing_or_null_body_returns_400_from_the_validation_filter(string rawBody)
    {
        // Binding does not stop these: the request arrives at ValidationFilter as null, and its null
        // check returns this 400. Without that check the validator would be handed a null model (most likely a 500).
        using var content = new StringContent(rawBody, System.Text.Encoding.UTF8, "application/json");

        var response = await Client(Guid.NewGuid()).PostAsync(Url, content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Request body is required.");
        (await RowCounts()).Should().Be((0, 0));
    }

    [Fact]
    public async Task AC2_name_is_trimmed_before_saving()
    {
        var response = await Client(Guid.NewGuid()).PostAsJsonAsync(Url, new { name = "  Sharma Family  " });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<CreateFamilyResult>())!.Name.Should().Be("Sharma Family");
    }

    [Fact]
    public async Task AC3_second_create_by_the_same_user_returns_409_and_writes_nothing()
    {
        var client = Client(Guid.NewGuid());
        (await client.PostAsJsonAsync(Url, new { name = "First" })).StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await client.PostAsJsonAsync(Url, new { name = "Second" });

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Detail.Should().Be("You already belong to a family.");
        (await RowCounts()).Should().Be((1, 1));
    }

    [Fact]
    public async Task AC4_request_without_a_user_returns_401_and_writes_nothing()
    {
        var response = await Client().PostAsJsonAsync(Url, new { name = "Sharma Family" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RowCounts()).Should().Be((0, 0));
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task AC4_request_with_an_invalid_user_header_returns_401(string header)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(UserHeader, header);

        var response = await client.PostAsJsonAsync(Url, new { name = "Sharma Family" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RowCounts()).Should().Be((0, 0));
    }

    [Fact]
    public async Task AC4_unauthenticated_invalid_body_still_returns_401_not_400()
    {
        var response = await Client().PostAsJsonAsync(Url, new { name = "" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("33333333-3333-3333-3333-333333333333")] // the dev header must not authenticate outside Dev/Testing
    public async Task AC4_outside_Development_and_Testing_an_unauthenticated_request_returns_401_not_500(string? header)
    {
        using var production = _factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        var client = production.CreateClient();
        if (header is not null) client.DefaultRequestHeaders.Add(UserHeader, header);

        var response = await client.PostAsJsonAsync(Url, new { name = "Sharma Family" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RowCounts()).Should().Be((0, 0));
    }
}
