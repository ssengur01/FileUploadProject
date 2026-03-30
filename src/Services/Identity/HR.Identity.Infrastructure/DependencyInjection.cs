using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using HR.Shared.Core.Interfaces;
using HR.Shared.Infrastructure.Repositories;
using HR.Shared.Infrastructure.Persistence;
using HR.Identity.Application.Interfaces;
using HR.Identity.Infrastructure.Services;

namespace HR.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // EF Core — PostgreSQL
        services.AddDbContext<Persistence.IdentityDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<DbContext>(provider => provider.GetRequiredService<Persistence.IdentityDbContext>());

        // Generic Repository & UnitOfWork
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // JWT Token Service
        services.AddScoped<ITokenService, TokenService>();

        return services;
    }
}
