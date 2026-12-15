using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Motor.Extensions.Hosting.BackgroundService;
using Motor.Extensions.Hosting.BackgroundService_IntegrationTest.TestExample;
using Motor.Extensions.TestUtilities;
using Xunit;

namespace Motor.Extensions.Hosting.BackgroundService_IntegrationTest;

public class BackgroundServiceTests
{
    // Note: Since .NET 10 BackgroundService.ExecuteAsync runs completely on a background thread. A plain BackgroundService
    // therefore no longer fails deterministically when it uses a service that is not started yet; it races with the
    // other hosted services. StartedBackgroundService avoids this by waiting until the application has started.
    [Fact]
    public async Task WaitUntilHealthy_SafeHostedService_StartsSuccessfully()
    {
        await using var host = MotorTestHost
            .BasedOn<ExampleProgram>()
            .ConfigureServices(services =>
            {
                services.AddHostedService<BackgroundStartupTask>();
                services.AddHostedService<SafeHostedService>();
            })
            .Build();
        var sharedService = host.Services.GetRequiredService<ISharedService>();

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!sharedService.IsFinished() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        Assert.True(sharedService.IsFinished());
    }

    public class SafeHostedService(
        ISharedService service,
        IHostApplicationLifetime appLifetime,
        ILogger<StartedBackgroundService> logger
    ) : StartedBackgroundService(appLifetime, logger)
    {
        protected override Task ExecuteWhenStartedAsync(CancellationToken ct)
        {
            if (!service.IsStarted())
            {
                throw new Exception("Service not started");
            }

            service.Finish();
            return Task.CompletedTask;
        }
    }

    public class BackgroundStartupTask(ISharedService sharedService) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            sharedService.Start();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
