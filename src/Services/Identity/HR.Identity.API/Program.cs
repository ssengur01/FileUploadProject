using HR.Identity.Infrastructure;
using HR.Shared.Messaging.Extensions;
using Prometheus;
using HR.Shared.Infrastructure.Services.Monitoring;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Prime Metrics
SessionMetrics.UserLoggedIn();
SessionMetrics.UserLoggedOut(DateTime.UtcNow);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Core layers
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(HR.Identity.Application.Features.Auth.Commands.Register.RegisterCommand).Assembly));

// Infrastructure (DB, Repositories, TokenService)
builder.Services.AddIdentityInfrastructure(builder.Configuration);

// Messaging (Kafka)
builder.Services.AddSharedMessaging(builder.Configuration);

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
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
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Key"]!))
    };
});

// Health Checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseCustomMonitoring();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapMetrics();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HR.Identity.Infrastructure.Persistence.IdentityDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
