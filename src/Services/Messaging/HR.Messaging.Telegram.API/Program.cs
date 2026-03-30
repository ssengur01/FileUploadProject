using HR.Messaging.Domain.Interfaces;
using HR.Messaging.Telegram.API.Consumers;
using HR.Messaging.Telegram.API.Providers;
using MassTransit;
using HR.Shared.Messaging.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Telegram Provider
builder.Services.AddTransient<INotificationProvider, MockTelegramProvider>();

// Messaging (Kafka)
builder.Services.AddSharedMessaging(builder.Configuration, typeof(TelegramNotificationConsumer).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
