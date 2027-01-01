using Microsoft.EntityFrameworkCore;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppService.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.ImplementSaaS;

public class PlatformSettingService : IPlatformSettingService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly HttpErrorHandler _errors;

    public PlatformSettingService(
        DataContext context,
        ITransactionManager transaction,
        HttpErrorHandler errors)
    {
        _context = context;
        _transaction = transaction;
        _errors = errors;
    }

    public async Task<ActionResponse<PlatformSetting>> GetAsync()
    {
        try
        {
            PlatformSetting? setting = await _context.PlatformSettings.AsNoTracking().FirstOrDefaultAsync();

            return new ActionResponse<PlatformSetting> { WasSuccess = true, Result = setting ?? new PlatformSetting() };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PlatformSetting>(exception);
        }
    }

    public async Task<ActionResponse<PlatformSetting>> SaveAsync(PlatformSetting model)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            //Siempre es el mismo registro, sin importar el Id que llegue
            PlatformSetting? current = await _context.PlatformSettings.FirstOrDefaultAsync();
            if (current == null)
            {
                current = new PlatformSetting();
                _context.PlatformSettings.Add(current);
            }

            current.UsdToCop = model.UsdToCop;
            current.SalesPhone = new string((model.SalesPhone ?? string.Empty).Where(char.IsDigit).ToArray());
            current.SalesEmail = model.SalesEmail?.Trim();

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return new ActionResponse<PlatformSetting> { WasSuccess = true, Result = current };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<PlatformSetting>(exception);
        }
    }
}
