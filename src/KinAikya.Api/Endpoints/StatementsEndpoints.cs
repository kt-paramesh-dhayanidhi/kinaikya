using KinAikya.Api.Http;
using KinAikya.Application.Features.Statements;

namespace KinAikya.Api.Endpoints;

public static class StatementsEndpoints
{
    public static IEndpointRouteBuilder MapStatementsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/statements").RequireAuthorization();

        // Multipart form: fields "issuer" (text), "file" and optional "password" (for a protected PDF). The endpoint only reads the form and maps the Result.
        group.MapPost("/", async (HttpRequest http, IStatementService service, CancellationToken ct) =>
        {
            if (!http.HasFormContentType)
                return NotAForm();

            IFormCollection form;
            try
            {
                form = await http.ReadFormAsync(ct);
            }
            catch (InvalidDataException)
            {
                return NotAForm(); // for example a multipart request without a boundary
            }

            var file = form.Files.GetFile("file");
            await using var content = file?.OpenReadStream() ?? Stream.Null;

            var request = new UploadStatementRequest(
                form["issuer"].ToString(),
                Path.GetFileName(file?.FileName ?? ""),
                file?.Length ?? 0,
                content,
                form["password"].ToString());

            return (await service.UploadAsync(request, ct)).ToHttp();
        });

        return app;
    }

    private static IResult NotAForm() => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Send multipart/form-data with the fields 'issuer' and 'file'.");
}
