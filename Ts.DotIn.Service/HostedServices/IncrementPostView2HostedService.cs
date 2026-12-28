using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ts.DotIn.Service.DataInterfaces;
namespace Ts.DotIn.Service.HostedServices
{
    public class IncrementPostView2HostedService : BackgroundService
    {
        private readonly IPostViewCounter postViewCounter;
        private readonly ILogger<IncrementPostView2HostedService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;

        public IncrementPostView2HostedService(IPostViewCounter postViewCounter,
            ILogger<IncrementPostView2HostedService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            this.postViewCounter = postViewCounter;
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("DotIn - IncrementPostView Hosted Service running.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var snapshot = postViewCounter.SnapshotAndReset();

                if (snapshot.Count > 0)
                {
                    await ProcessWorkAsync(snapshot, stoppingToken);
                    logger.LogInformation($"DotIn - Database Processing: Incremented total views.");
                }
                else
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        logger.LogInformation("DotIn - IncrementPostView Hosted Service delay canceled.");
                    }
                }
            }

            logger.LogInformation("DotIn - IncrementPostView Hosted Service stopping.");
        }

        private async Task ProcessWorkAsync(Dictionary<int, int> data, CancellationToken cancellationToken)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var postService = scope.ServiceProvider.GetRequiredService<IPostService>();
            try
            {
                await postService.IncrementPostView2ForPostIdsAsync(data, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("DotIn - IncrementPostView Hosted Service operation canceled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotIn - Error while incrementing the post view.");
            }
        }
    }
}
