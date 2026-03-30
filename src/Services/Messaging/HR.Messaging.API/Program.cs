using HR.Messaging.Application;
using HR.Messaging.Infrastructure;
using Prometheus;
using HR.Shared.Infrastructure.Services.Monitoring;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Messaging Microservice Layers
builder.Services.AddMessagingApplication(builder.Configuration);
builder.Services.AddMessagingInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.UseCustomMonitoring();
app.MapControllers();
app.MapMetrics();

app.Run();
