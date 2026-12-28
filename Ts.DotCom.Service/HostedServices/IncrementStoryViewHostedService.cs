using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ts.DotCom.Service.DataInterfaces;
namespace Ts.DotCom.Service.HostedServices
{
    [Obsolete($"This hosted service is deprecated. Please use {nameof(IncrementStoryView2HostedService)} instead.")]
    public class IncrementStoryViewHostedService : BackgroundService
    {
        private readonly IStoryQueue storyQueue;
        private readonly ILogger<IncrementStoryViewHostedService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;

        public IncrementStoryViewHostedService(IStoryQueue storyQueue,
            ILogger<IncrementStoryViewHostedService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            this.storyQueue = storyQueue;
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("DotCom - IncrementStoryView Hosted Service running.");

            while (!stoppingToken.IsCancellationRequested)
            {
                if (!storyQueue.IsEmpty)
                {
                    var ids = storyQueue.DequeueAll();
                    await ProcessWorkAsync(ids, stoppingToken);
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
                        logger.LogInformation("DotCom - IncrementStoryView Hosted Service delay was canceled.");
                    }
                }
            }

            logger.LogInformation("DotCom - IncrementStoryView Hosted Service stopping.");
        }

        private async Task ProcessWorkAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var storyService = scope.ServiceProvider.GetRequiredService<IStoryService>();
            try
            {
                await storyService.IncrementStoryViewForStoryIdsAsync(ids, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("DotCom - IncrementStoryView Hosted Service operation was canceled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotCom - Error while incrementing the story view.");
            }
        }
    }
}
