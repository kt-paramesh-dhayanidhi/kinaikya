using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using KinAikya.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// Full HTTP pipeline for POST /api/v1/statements, set up like CreateFamilyEndpointTests: "Testing" environment, dev header
/// auth, and a private shared-cache in-memory SQLite database per test class instance.
/// </summary>
public abstract class StatementEndpointTestBase : IDisposable
{
    protected const string Url = "/api/v1/statements";
    private const string UserHeader = "X-User-Id";

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString;
    private readonly SqliteConnection _keepAlive;
    protected readonly WebApplicationFactory<Program> Factory;

    protected StatementEndpointTestBase()
    {
        _connectionString = $"Data Source=file:statements-{Guid.NewGuid():N}?mode=memory&cache=shared;Foreign Keys=True";
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:Default", _connectionString);
        });

        using var scope = Factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KinAikyaDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        Factory.Dispose();
        _keepAlive.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>A client for a new user who already has a family (uploads by a user without a family return 409).</summary>
    protected async Task<HttpClient> FamilyMemberClient()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(UserHeader, Guid.NewGuid().ToString());
        var created = await client.PostAsJsonAsync("/api/v1/families", new { name = "Test Family" });
        created.StatusCode.Should().Be(HttpStatusCode.Created, "test setup: the uploader must belong to a family");
        return client;
    }

    /// <summary>multipart/form-data with "issuer", "file" and, when given, "password" (human decision 1).</summary>
    protected static async Task<HttpResponseMessage> Upload(
        HttpClient client, string issuer, string fileName, byte[] content, string? password = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(issuer), "issuer");
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        if (password is not null)
            form.Add(new StringContent(password), "password");
        return await client.PostAsync(Url, form);
    }

    /// <summary>
    /// The shape existing rejections use (ResultHttpExtensions): 400 ValidationProblem with an errors map. Human decision 2:
    /// the key is "file" and a message names the cause in plain English.
    /// </summary>
    protected static async Task ShouldBeRejectedWithFileError(HttpResponseMessage response, string expectedCause)
    {
        var messages = await FileErrorMessages(response);
        messages.Should().Contain(m => m.Contains(expectedCause, StringComparison.OrdinalIgnoreCase),
            "the rejection reason must name the cause ('{0}')", expectedCause);
    }

    /// <summary>Asserts a 400 ValidationProblem with a "file" error and returns that error's messages.</summary>
    protected static async Task<string[]> FileErrorMessages(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, "the file must be rejected; body was: {0}", body);
        var problem = JsonSerializer.Deserialize<HttpValidationProblemDetails>(body, Web);
        problem.Should().NotBeNull("body was: {0}", body);
        problem!.Errors.Should().ContainKey("file", "rejections of the uploaded file are reported under 'file'; body was: {0}", body);
        return problem.Errors["file"];
    }

    protected static async Task<UploadResponse> ShouldBeImported(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, "the file must be imported; body was: {0}", body);
        return JsonSerializer.Deserialize<UploadResponse>(body, Web)!;
    }

    /// <summary>The documented 200 body (spec "Response 200 OK"), read independently of the production DTO.</summary>
    protected sealed record UploadResponse(
        string Issuer, string FileName, int RowsParsed, DateOnly? PeriodFrom, DateOnly? PeriodTo, bool Stored);

    /// <summary>
    /// Counts imported transaction rows straight from SQLite. There is no Transaction entity yet, so the table is found by name
    /// (any user table whose name contains "transaction"). While none exists this FAILS: "nothing half-imported" and
    /// "persists every row" cannot be verified until transactions are stored, so a missing table must not count as zero.
    /// </summary>
    protected async Task<long> PersistedTransactionCount()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var tables = new List<string>();
        await using (var find = connection.CreateCommand())
        {
            find.CommandText =
                "SELECT name FROM sqlite_master WHERE type = 'table' AND name LIKE '%transaction%' " +
                "AND name NOT LIKE 'sqlite\\_%' ESCAPE '\\' AND name NOT LIKE '\\_\\_%' ESCAPE '\\'";
            await using var reader = await find.ExecuteReaderAsync();
            while (await reader.ReadAsync()) tables.Add(reader.GetString(0));
        }

        tables.Should().ContainSingle(
            "imported transactions must be stored in one transactions table (BR-02 'nothing half-imported' is about what is " +
            "persisted); tables found: [{0}]. Persisting transactions is not implemented yet", string.Join(", ", tables));

        await using var count = connection.CreateCommand();
        count.CommandText = $"SELECT COUNT(*) FROM \"{tables[0]}\"";
        return (long)(await count.ExecuteScalarAsync())!;
    }
}
