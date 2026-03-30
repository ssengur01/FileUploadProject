using Prometheus;
using System;
using System.Security.Claims;

namespace HR.Shared.Infrastructure.Services.Monitoring
{
    public static class SessionMetrics
    {
        private static readonly Gauge ActiveSessions = Metrics.CreateGauge(
            "user_active_sessions", 
            "Number of currently active user sessions");

        private static readonly Histogram SessionDuration = Metrics.CreateHistogram(
            "user_session_duration_seconds", 
            "Duration of user sessions in seconds",
            new HistogramConfiguration
            {
                Buckets = new double[] { 60, 300, 600, 1800, 3600, 7200, 14400 } // 1m, 5m, 10m, 30m, 1h, 2h, 4h
            });

        public static void UserLoggedIn()
        {
            ActiveSessions.Inc();
        }

        public static void UserLoggedOut(DateTime loginTime)
        {
            ActiveSessions.Dec();
            var duration = (DateTime.UtcNow - loginTime).TotalSeconds;
            if (duration > 0)
            {
                SessionDuration.Observe(duration);
            }
        }
    }
}
