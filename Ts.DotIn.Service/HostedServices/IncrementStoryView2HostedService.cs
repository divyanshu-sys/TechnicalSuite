using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ts.DotIn.Service.DataInterfaces;
namespace Ts.DotIn.Service.HostedServices
{
    public class IncrementStoryView2HostedService : BackgroundService
    {
        private readonly IStoryViewCounter storyViewCounter;
        private readonly ILogger<IncrementStoryView2HostedService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;

        public IncrementStoryView2HostedService(IStoryViewCounter storyViewCounter,
            ILogger<IncrementStoryView2HostedService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            this.storyViewCounter = storyViewCounter;
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("DotIn - IncrementStoryView Hosted Service running.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var snapshot = storyViewCounter.SnapshotAndReset();

                if (snapshot.Count > 0)
                {
                    await ProcessWorkAsync(snapshot, stoppingToken);
                    logger.LogInformation($"DotIn - Database Processing: Incremented total views.");
                }
                else
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(11), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        logger.LogInformation("DotIn - IncrementStoryView Hosted Service delay canceled.");
                    }
                }
            }

            logger.LogInformation("DotIn - IncrementStoryView Hosted Service stopping.");
        }

        private async Task ProcessWorkAsync(Dictionary<int, int> data, CancellationToken cancellationToken)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var storyService = scope.ServiceProvider.GetRequiredService<IStoryService>();
            try
            {
                await storyService.IncrementStoryView2ForStoryIdsAsync(data, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("DotIn - IncrementStoryView Hosted Service operation canceled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotIn - Error while incrementing the story view.");
            }
        }
    }
}
