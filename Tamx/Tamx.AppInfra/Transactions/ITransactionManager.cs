using Microsoft.EntityFrameworkCore.Storage;

namespace Tamx.AppInfra.Transactions;

public interface ITransactionManager : IDisposable
{
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
    Task<int> SaveChangesAsync();
    IDbContextTransaction? GetCurrentTransaction();

}