using Microsoft.EntityFrameworkCore.Storage;
using Ts.Infra.ShopIn.Data.Context;
using Ts.ShopIn.Domain.Interfaces;
namespace Ts.Infra.ShopIn.Data.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private IBlogRepository _blogRepository;
        private ICartRepository _cartRepository;
        private IClientUserRepository _clientUserRepository;
        private IRefreshTokenRepository _refreshTokenRepository;
        private IOrderDetailRepository _orderDetailRepository;
        private IOrderDetailStatusHistoryRepository _orderDetailStatusHistoryRepository;
        private IOrderRepository _orderRepository;
        private IPaymentRepository _paymentRepository;
        private IPaymentStatusHistoryRepository _paymentStatusHistoryRepository;
        private IProductDetailRepository _productDetailRepository;
        private IProductDetailDocumentRepository _productDetailDocumentRepository;
        private IProductRepository _productRepository;
        private ILoginLogRepository _loginLogRepository;
        private INextUserSettingRepository _nextUserSettingRepository;
        private INextOrderSettingRepository _nextOrderSettingRepository;
        private bool disposedValue;

        public IBlogRepository BlogRepo => _blogRepository ??= new BlogRepository(dbContext);
        public ICartRepository CartRepo => _cartRepository ??= new CartRepository(dbContext);
        public IClientUserRepository ClientUserRepo => _clientUserRepository ??= new ClientUserRepository(dbContext);
        public IRefreshTokenRepository RefreshTokenRepo => _refreshTokenRepository ??= new RefreshTokenRepository(dbContext);
        public IOrderDetailRepository OrderDetailRepo => _orderDetailRepository ??= new OrderDetailRepository(dbContext);
        public IOrderDetailStatusHistoryRepository OrderDetailStatusHistoryRepo => _orderDetailStatusHistoryRepository ??= new OrderDetailStatusHistoryRepository(dbContext);
        public IOrderRepository OrderRepo => _orderRepository ??= new OrderRepository(dbContext);
        public IPaymentRepository PaymentRepo => _paymentRepository ??= new PaymentRepository(dbContext);
        public IPaymentStatusHistoryRepository PaymentStatusHistoryRepo => _paymentStatusHistoryRepository ??= new PaymentStatusHistoryRepository(dbContext);
        public IProductDetailRepository ProductDetailRepo => _productDetailRepository ??= new ProductDetailRepository(dbContext);
        public IProductDetailDocumentRepository ProductDetailDocumentRepo => _productDetailDocumentRepository ??= new ProductDetailDocumentRepository(dbContext);
        public IProductRepository ProductRepo => _productRepository ??= new ProductRepository(dbContext);
        public ILoginLogRepository LoginLogRepo => _loginLogRepository ??= new LoginLogRepository(dbContext);
        public INextUserSettingRepository NextUserSettingRepo => _nextUserSettingRepository ??= new NextUserSettingRepository(dbContext);
        public INextOrderSettingRepository NextOrderSettingRepo => _nextOrderSettingRepository ??= new NextOrderSettingRepository(dbContext);

        private readonly ShopInDbContext dbContext;

        public UnitOfWork(ShopInDbContext dbContext)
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

                _blogRepository = null;
                _cartRepository = null;
                _clientUserRepository = null;
                _refreshTokenRepository = null;
                _orderDetailRepository = null;
                _orderDetailStatusHistoryRepository = null;
                _orderRepository = null;
                _paymentRepository = null;
                _paymentStatusHistoryRepository = null;
                _productDetailRepository = null;
                _productDetailDocumentRepository = null;
                _productRepository = null;
                _loginLogRepository = null;
                _nextUserSettingRepository = null;
                _nextOrderSettingRepository = null;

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
