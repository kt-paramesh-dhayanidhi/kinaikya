using KinAikya.Api.Http;
using KinAikya.Application.Features.Families;

namespace KinAikya.Api.Endpoints;

public static class FamiliesEndpoints
{
    public static IEndpointRouteBuilder MapFamiliesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/families").RequireAuthorization();

        // 201 without a Location header until a GET family endpoint exists.
        group.MapPost("/", async (CreateFamilyRequest request, IFamilyService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToHttp(StatusCodes.Status201Created))
            .AddEndpointFilter<ValidationFilter<CreateFamilyRequest>>();

        return app;
    }
}
