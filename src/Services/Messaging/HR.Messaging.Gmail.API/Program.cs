using HR.Messaging.Domain.Interfaces;
using HR.Messaging.Gmail.API.Consumers;
using HR.Messaging.Gmail.API.Providers;
using HR.Messaging.Gmail.API.Services;
using MassTransit;
using HR.Shared.Messaging.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Gmail Provider
builder.Services.AddHttpClient();
builder.Services.AddScoped<IMinioDownloadService, MinioDownloadService>();
builder.Services.AddTransient<INotificationProvider, GmailSmtpProvider>();

// Messaging (Kafka)
builder.Services.AddSharedMessaging(builder.Configuration, typeof(GmailNotificationConsumer).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
