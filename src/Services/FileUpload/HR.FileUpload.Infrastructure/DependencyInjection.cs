using HR.FileUpload.Application.Interfaces;
using HR.FileUpload.Infrastructure.GrpcClients;
using HR.FileUpload.Infrastructure.Services;
using HR.Shared.Contracts.Grpc;
using HR.Shared.Core.Interfaces;
using HR.Shared.Infrastructure.Persistence;
using HR.Shared.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;

namespace HR.FileUpload.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFileUploadInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── EF Core — PostgreSQL ─────────────────────────────────────────────
        services.AddDbContext<Persistence.FileUploadDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<DbContext>(provider =>
            provider.GetRequiredService<Persistence.FileUploadDbContext>());

        // ── Generic Repository & Unit of Work ────────────────────────────────
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── MinIO Client ─────────────────────────────────────────────────────
        services.AddMinio(client => client
            .WithEndpoint(configuration["MinIO:Endpoint"] ?? "localhost:9000")
            .WithCredentials(
                configuration["MinIO:AccessKey"] ?? "minioadmin",
                configuration["MinIO:SecretKey"] ?? "minioadmin")
            .WithSSL(false)
            .Build());

        services.AddScoped<IMinioService, MinioService>();

        // ── gRPC Client → User Servisi ────────────────────────────────────────
        var userGrpcUrl = configuration["UserGrpc:BaseUrl"] ?? "http://user-api:8082";
        services.AddGrpcClient<UserGrpcService.UserGrpcServiceClient>(o =>
        {
            o.Address = new Uri(userGrpcUrl);
        });
        services.AddScoped<IUserGrpcClient, UserGrpcClient>();

        return services;
    }
}
