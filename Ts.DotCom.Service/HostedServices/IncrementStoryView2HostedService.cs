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

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("DotIn - IncrementStoryView Hosted Service running.");

            while (!cancellationToken.IsCancellationRequested)
            {
                var snapshot = storyViewCounter.SnapshotAndReset();

                if (snapshot.Count > 0)
                {
                    await ProcessWorkAsync(snapshot, cancellationToken);
                    logger.LogInformation($"DotIn - Database Processing: Incremented total views.");
                }
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(13), cancellationToken);
                }
                catch (OperationCanceledException ex)
                {
                    logger.LogInformation(ex, "DotIn - IncrementStoryView Hosted Service canceled during delay.");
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
            catch (OperationCanceledException ex)
            {
                logger.LogInformation(ex, "DotIn - IncrementStoryView Hosted Service canceled during processing.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotIn - Error while incrementing the story view.");
            }
        }
    }
}
