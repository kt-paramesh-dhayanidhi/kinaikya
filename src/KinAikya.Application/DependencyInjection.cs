using FluentValidation;
using KinAikya.Application.Features.Families;
using KinAikya.Application.Features.Statements;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IFamilyService, FamilyService>();
        services.AddScoped<IStatementService, StatementService>();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: false);
        return services;
    }
}
