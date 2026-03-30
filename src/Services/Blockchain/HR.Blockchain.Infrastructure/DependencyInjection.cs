using HR.Blockchain.Domain.Interfaces;
using HR.Blockchain.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Blockchain.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IBlockchainEngine, BlockchainEngine>();
        return services;
    }
}
