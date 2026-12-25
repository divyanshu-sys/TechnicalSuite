using Microsoft.EntityFrameworkCore.Storage;

namespace Ts.DotIn.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IPostRepository PostRepo { get; }
        IStoryRepository StoryRepo { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        IExecutionStrategy CreateExecutionStrategy();
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitAsync(CancellationToken cancellationToken = default);
        Task RollbackAsync(CancellationToken cancellationToken = default);
    }
}
