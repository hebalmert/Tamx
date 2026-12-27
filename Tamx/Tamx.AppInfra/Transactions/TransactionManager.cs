using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;

namespace Tamx.AppInfra.Transactions;

public class TransactionManager : ITransactionManager
{
    private readonly DataContext _context;
    private readonly IStringLocalizer _localizer;
    private IDbContextTransaction? _transaction;

    public TransactionManager(DataContext context, IStringLocalizer localizer)
    {
        _context = context;
        _localizer = localizer;
    }

    public async Task BeginTransactionAsync()
    {
        if (_transaction != null)
            throw new InvalidOperationException(_localizer[nameof(Resource.Transaction_AlreadyActive)]);

        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction == null)
            throw new InvalidOperationException(_localizer[nameof(Resource.Transaction_NoActiveToCommit)]);

        await _transaction.CommitAsync();
        await CloseAsync();
    }

    public async Task RollbackTransactionAsync()
    {
        //Sin transaccion abierta no hay nada que deshacer: no debe tapar el error original
        if (_transaction == null) return;

        await _transaction.RollbackAsync();
        await CloseAsync();
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public IDbContextTransaction? GetCurrentTransaction()
    {
        return _transaction;
    }


    private async Task CloseAsync()
    {
        await _transaction!.DisposeAsync();
        _transaction = null;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
    }
}