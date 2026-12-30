using KinAikya.Api.Auth;
using KinAikya.Api.Endpoints;
using KinAikya.Application;
using KinAikya.Application.Abstractions;
using KinAikya.Infrastructure;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default"));
builder.Services.AddScoped<ICurrentUser, ClaimsCurrentUser>();

// TEMPORARY until the Login slice adds JWT bearer.
// Development and Testing: header-based dev authentication is the default scheme.
// Every other environment: a reject-all scheme, so protected endpoints return 401 (never 500) and the dev header is ignored.
if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddAuthentication(DevHeaderAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, DevHeaderAuthenticationHandler>(
            DevHeaderAuthenticationHandler.SchemeName, _ => { });
}
else
{
    builder.Services.AddAuthentication(RejectAllAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, RejectAllAuthenticationHandler>(
            RejectAllAuthenticationHandler.SchemeName, _ => { });
}
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler(); // ProblemDetails, no stack traces
app.UseAuthentication();
app.UseAuthorization();

app.MapFamiliesEndpoints();
app.MapStatementsEndpoints();

app.Run();

public partial class Program { }
