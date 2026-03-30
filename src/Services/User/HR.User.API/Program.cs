using System.Text;
using Prometheus;
using HR.Shared.Infrastructure.Services.Monitoring;
using HR.Shared.Core.Interfaces;
using HR.Shared.Infrastructure.Services;
using HR.Shared.Messaging.Extensions;
using HR.User.Application.Consumers;
using HR.User.Infrastructure;
using HR.User.API.GrpcServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ─── Kestrel: REST (HTTP/1.1 → :8080) + gRPC (HTTP/2 → :8082) ───────────────
builder.WebHost.ConfigureKestrel(opts =>
{
    // REST API portu
    opts.ListenAnyIP(8080, lo => lo.Protocols = HttpProtocols.Http1);
    // gRPC portu (HTTP/2 zorunlu)
    opts.ListenAnyIP(8082, lo => lo.Protocols = HttpProtocols.Http2);
});

// ─── Controllers ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization. Örnek: 'Bearer {token}'",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ─── gRPC Server ──────────────────────────────────────────────────────────────
builder.Services.AddGrpc(opts =>
{
    opts.EnableDetailedErrors = true; // Geliştirme/Debug için detaylı hata mesajları
});

// ─── JWT Authentication ───────────────────────────────────────────────────────
var jwtKey = builder.Configuration["JwtSettings:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

// ─── Current User (JWT helper) ────────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// ─── MediatR (Application handlers) ─────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(HR.User.Application.Consumers.UserRegisteredEventConsumer).Assembly));

// ─── Infrastructure (DB + Repos) ─────────────────────────────────────────────
builder.Services.AddUserInfrastructure(builder.Configuration);

// ─── Messaging (MassTransit + Kafka + Consumer) ───────────────────────────
builder.Services.AddSharedMessaging(builder.Configuration, typeof(UserRegisteredEventConsumer).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseCustomMonitoring();

// ─── REST Endpoint'leri ───────────────────────────────────────────────────────
app.MapControllers();
app.MapMetrics();

// ─── gRPC Endpoint'i ──────────────────────────────────────────────────────────
app.MapGrpcService<UserGrpcServer>();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HR.User.Infrastructure.Persistence.UserDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
