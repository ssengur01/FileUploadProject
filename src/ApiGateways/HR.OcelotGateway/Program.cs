using System.Text;
using Prometheus;
using HR.Shared.Infrastructure.Services.Monitoring;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Polly;

var builder = WebApplication.CreateBuilder(args);

// Çevre ortamına göre doğru ocelot config'ini yükle:
// Development → ocelot.json, Docker → ocelot.Docker.json
var env = builder.Environment.EnvironmentName;
builder.Configuration
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"ocelot.{env}.json", optional: true, reloadOnChange: true);

// ─── JWT Authentication ───────────────────────────────────────────────────────
var jwtKey = builder.Configuration["JwtSettings:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer("GatewayKey", options =>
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

// ─── Ocelot ──────────────────────────────────────────────────────────────────
builder.Services.AddOcelot(builder.Configuration)
    .AddPolly();

// CORS Policy (Frontend için)
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("*")
              .WithOrigins(
                  "http://localhost:3000",  // React dev server
                  "http://localhost:5173"   // Vite dev server
              );
    });
});

var app = builder.Build();

app.UseCors("CorsPolicy");
app.UseCustomMonitoring();

// Enable WebSockets before Ocelot for SignalR support
app.UseWebSockets();

// Fix favicon 404 error
app.MapGet("/favicon.ico", () => Results.NoContent());
app.MapMetrics();

// Ocelot Middleware (tüm trafiği yönetir)
await app.UseOcelot();

app.Run();
