using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ts.DotIn.Service.DataInterfaces;
namespace Ts.DotIn.Service.HostedServices
{
    [Obsolete($"This hosted service is deprecated. Please use {nameof(IncrementPostView2HostedService)} instead.")]
    public class IncrementPostViewHostedService : BackgroundService
    {
        private readonly IPostQueue postQueue;
        private readonly ILogger<IncrementPostViewHostedService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;

        public IncrementPostViewHostedService(IPostQueue postQueue,
            ILogger<IncrementPostViewHostedService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            this.postQueue = postQueue;
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("DotIn - IncrementPostView Hosted Service running.");

            while (!cancellationToken.IsCancellationRequested)
            {
                if (!postQueue.IsEmpty)
                {
                    var ids = postQueue.DequeueAll();
                    await ProcessWorkAsync(ids, cancellationToken);
                    logger.LogInformation($"DotIn - Database Processing: Incremented total views.");
                }
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                }
                catch (OperationCanceledException ex)
                {
                    logger.LogInformation(ex, "DotIn - IncrementPostView Hosted Service operation canceled during delay.");
                }
            }

            logger.LogInformation("DotIn - IncrementPostView Hosted Service stopping.");
        }

        private async Task ProcessWorkAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var postService = scope.ServiceProvider.GetRequiredService<IPostService>();
            try
            {
                await postService.IncrementPostViewForPostIdsAsync(ids, cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                logger.LogInformation(ex, "DotIn - IncrementPostView Hosted Service operation canceled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DotIn - Error while incrementing the post view.");
            }
        }
    }
}
