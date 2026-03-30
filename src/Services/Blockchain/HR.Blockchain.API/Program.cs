using HR.Blockchain.Application;
using HR.Blockchain.Infrastructure;
using Prometheus;
using HR.Shared.Infrastructure.Services.Monitoring;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Layer extensions
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure();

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
