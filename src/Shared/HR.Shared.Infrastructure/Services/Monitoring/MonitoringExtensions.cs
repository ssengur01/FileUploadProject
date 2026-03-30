using Microsoft.AspNetCore.Builder;
using Prometheus;
using HR.Shared.Infrastructure.Middleware;

namespace HR.Shared.Infrastructure.Services.Monitoring
{
    public static class MonitoringExtensions
    {
        public static IApplicationBuilder UseCustomMonitoring(this IApplicationBuilder app)
        {
            // 1. Add Device Detection Middleware
            app.UseMiddleware<DeviceDetectionMiddleware>();

            // 2. Configure HttpMetrics with custom labels
            app.UseHttpMetrics(options =>
            {
                // In v8, we can add custom labels directly using the AddCustomLabel extension
                // but we must ensure we have the correct using and package.
                options.AddCustomLabel("device_type", context => 
                    context.Items["DeviceType"]?.ToString() ?? "Unknown");
                
                options.AddCustomLabel("endpoint", context => 
                    context.Request.Path.ToString());
            });

            return app;
        }
    }
}
