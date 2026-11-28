using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.UI.Services
{
    public class SessionTimeoutBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SessionTimeoutBackgroundService> _logger;
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
        private const int InactivityTimeoutMinutes = 3;

        public SessionTimeoutBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<SessionTimeoutBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var monitoringService = scope.ServiceProvider.GetRequiredService<IUserMonitoringService>();
                    await monitoringService.CloseExpiredSessionsAsync(InactivityTimeoutMinutes);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error closing expired user sessions.");
                }

                await Task.Delay(CheckInterval, stoppingToken);
            }
        }
    }
}
