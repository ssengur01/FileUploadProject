using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace HR.Shared.Infrastructure.Middleware
{
    public class DeviceDetectionMiddleware
    {
        private readonly RequestDelegate _next;

        public DeviceDetectionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var userAgent = context.Request.Headers["User-Agent"].ToString();
            string device = "Desktop";

            if (userAgent.Contains("Mobile") || userAgent.Contains("Android") || userAgent.Contains("iPhone"))
            {
                device = "Mobile";
            }
            else if (userAgent.Contains("Tablet") || userAgent.Contains("iPad"))
            {
                device = "Tablet";
            }
            else if (userAgent.Contains("bot") || userAgent.Contains("spider") || userAgent.Contains("crawl"))
            {
                device = "Bot";
            }

            context.Items["DeviceType"] = device;

            await _next(context);
        }
    }
}
