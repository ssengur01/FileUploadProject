using HR.Messaging.Domain.Interfaces;
using HR.Messaging.WhatsApp.API.Consumers;
using HR.Messaging.WhatsApp.API.Providers;
using MassTransit;
using HR.Shared.Messaging.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// WhatsApp Provider
builder.Services.AddTransient<INotificationProvider, MockWhatsAppProvider>();

// Messaging (Kafka)
builder.Services.AddSharedMessaging(builder.Configuration, typeof(WhatsAppNotificationConsumer).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "Docker")
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
