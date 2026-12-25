using Microsoft.EntityFrameworkCore.Storage;
using Ts.DotCom.Domain.Interfaces;
using Ts.Infra.DotCom.Data.Context;
namespace Ts.Infra.DotCom.Data.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private IPostRepository _postRepository;
        private IStoryRepository _storyRepository;
        private bool disposedValue;

        public IPostRepository PostRepo => _postRepository ??= new PostRepository(dbContext);
        public IStoryRepository StoryRepo => _storyRepository ??= new StoryRepository(dbContext);

        private readonly DotComDbContext dbContext;

        public UnitOfWork(DotComDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.SaveChangesAsync(cancellationToken);
        }

        public IExecutionStrategy CreateExecutionStrategy()
        {
            return dbContext.Database.CreateExecutionStrategy();
        }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.Database.CurrentTransaction == null ? Task.CompletedTask : dbContext.Database.CurrentTransaction.CommitAsync(cancellationToken);
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            return dbContext.Database.CurrentTransaction.RollbackAsync(cancellationToken);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    dbContext.Dispose();
                }

                _postRepository = null;
                _storyRepository = null;

                disposedValue = true;
            }
        }

        // ~UnitOfWork()
        // {
        //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        //     Dispose(disposing: false);
        // }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
