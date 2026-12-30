using KinAikya.Application.Abstractions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;
using KinAikya.Infrastructure.Persistence;
using KinAikya.Infrastructure.Statements;
using KinAikya.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.Infrastructure;

public static class DependencyInjection
{
    // The connection string comes from configuration (ConnectionStrings:Default) and must include
    // "Foreign Keys=True". WAL deliberately off for this slice (docs/PLAN.md).
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' is not configured.");
        }

        services.AddDbContext<KinAikyaDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IKinAikyaDbContext>(sp => sp.GetRequiredService<KinAikyaDbContext>());
        services.AddSingleton<IClock, SystemClock>();
        // One parser per issuer and format (ADR 0002). Add the next issuer here; the upload service does not change.
        services.AddSingleton<IStatementParser, SbiCsvStatementParser>();
        services.AddSingleton<IStatementParser, SbiPdfStatementParser>();
        services.AddSingleton<IStatementParser, AxisXlsxStatementParser>();
        services.AddSingleton<IStatementParser, AxisCreditCardPdfStatementParser>();
        services.AddSingleton<IStatementParser, DbsCsvStatementParser>();
        // These issuers have a savings and a credit card CSV; the header row tells them apart (ADR 0013).
        services.AddSingleton<IStatementParser>(new HeaderDetectingCsvParser(
            Issuer.Hdfc, new HdfcCsvStatementParser(), new HdfcCreditCardCsvStatementParser()));
        services.AddSingleton<IStatementParser>(new HeaderDetectingCsvParser(
            Issuer.Icici, new IciciCsvStatementParser(), new IciciCreditCardCsvStatementParser()));
        return services;
    }
}
