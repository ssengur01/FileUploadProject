using HR.Metadata.Application.Interfaces;
using HR.Metadata.Infrastructure.GrpcClients;
using HR.Metadata.Infrastructure.Services;
using HR.Shared.Contracts.Grpc;
using HR.Shared.Core.Interfaces;
using HR.Shared.Infrastructure.Persistence;
using HR.Shared.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nest;

namespace HR.Metadata.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMetadataInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── EF Core — PostgreSQL ─────────────────────────────────────────────
        services.AddDbContext<Persistence.MetadataDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<DbContext>(provider =>
            provider.GetRequiredService<Persistence.MetadataDbContext>());

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── ElasticSearch (NEST 7.x) ─────────────────────────────────────────
        var elasticUrl = configuration["ElasticSearch:Url"] ?? "http://localhost:9200";
        var settings = new ConnectionSettings(new Uri(elasticUrl))
            .DefaultMappingFor<ElasticDocumentDto>(m => m
                .IndexName("hr-pdf-metadata")
                .PropertyName(p => p.UserId, "userId")
                .PropertyName(p => p.UniqueId, "uniqueId")
                .PropertyName(p => p.FileName, "fileName")
                .PropertyName(p => p.Author, "author")
                .PropertyName(p => p.Title, "title")
                .PropertyName(p => p.Tags, "tags")
                .PropertyName(p => p.UploadedAt, "uploadedAt")
                .PropertyName(p => p.PageNumber, "pageNumber")
            );

        var elasticClient = new ElasticClient(settings);
        services.AddSingleton<IElasticClient>(elasticClient);
        services.AddScoped<IElasticSearchService, ElasticSearchService>();

        // ── PDF Extractor & Tagging ──────────────────────────────────────────
        services.AddScoped<IPdfExtractorService, PdfExtractorService>();
        services.AddHttpClient<ITaggingService, TaggingService>();

        // ── MinIO Download (presigned URL üzerinden HTTP) ─────────────────────
        services.AddHttpClient<IMinioDownloadService, MinioDownloadService>();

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
