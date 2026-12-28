using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ts.DotCom.Service.DataInterfaces;
namespace Ts.DotCom.Service.HostedServices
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
            logger.LogInformation("DotCom - IncrementStoryView Hosted Service running.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var snapshot = storyViewCounter.SnapshotAndReset();

                if (snapshot.Count > 0)
                {
                    await ProcessWorkAsync(snapshot, stoppingToken);
                    logger.LogInformation($"DotCom - Database Processing: Incremented total views.");
                }
                else
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(13), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        logger.LogInformation("DotCom - IncrementStoryView Hosted Service canceled during delay.");
                    }
                }
            }

            logger.LogInformation("DotCom - IncrementStoryView Hosted Service stopping.");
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
                logger.LogInformation("DotCom - IncrementStoryView Hosted Service canceled during processing.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotCom - Error while incrementing the story view.");
            }
        }
    }
}
