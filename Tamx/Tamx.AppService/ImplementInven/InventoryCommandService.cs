using Microsoft.Extensions.Localization;
using Tamx.xLanguage.Resources;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementInven;

public class InventoryCommandService : IInventoryCommandService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IRegisterService _registers;

    private readonly IWorkshopContext _workshops;
    public InventoryCommandService(DataContext context, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer, IRegisterService registers, IWorkshopContext workshops)
    {
        _workshops = workshops;
        _context = context;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _registers = registers;
    }

    public async Task<ActionResponse<Guid>> TransferAsync(InventoryTransferDTO model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            // Validacion de la solicitud
            if (model.Quantity <= 0) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_QuantityRequired)]);
            if (!ResponsibleIsValid(model.ResponsibleName)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_ResponsibleRequired)]);
            if (model.FromProductStorageId == model.ToProductStorageId) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_SameStorage)]);
            if (!await IsValidAsync(model.ProductId, model.FromProductStorageId, user.CorporationId!.Value)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_InvalidProduct)]);
            if (!await StorageIsValidAsync(model.ToProductStorageId, user.CorporationId.Value)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_SelectStorageError)]);

            if (!await IsInWorkshopAsync(model.FromProductStorageId, user)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_SelectStorageError)]);

            // El stock de origen debe existir y ser suficiente
            ProductStock? source = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.FromProductStorageId);
            if (source == null) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_NoStock)]);
            if (source.Stock < model.Quantity) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_NotEnoughStock), source.Stock, model.Quantity]);

            string reason = string.IsNullOrWhiteSpace(model.Reason) ? _localizer[nameof(Resource.Inv_TransferReason)] : model.Reason!.Trim();

            //El numero se toma dentro de la transaccion: si algo falla, tambien se devuelve
            int number = await _registers.GetNextNumberAsync(RegisterNumberType.Transfer, user.CorporationId.Value);
            string responsible = model.ResponsibleName!.Trim();

            // Salida de la bodega de origen
            decimal sourceBefore = source.Stock;
            source.ReduceStock(model.Quantity);
            InventoryMovement output = BuildMovement(user, InventoryMovementType.TransferOut, model.ProductId,
                model.FromProductStorageId, -model.Quantity, sourceBefore, source.Stock, reason, number, responsible);
            _context.InventoryMovements.Add(output);

            // Entrada en la bodega de destino (se crea el stock si no existia)
            ProductStock? target = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
                && item.ProductId == model.ProductId && item.ProductStorageId == model.ToProductStorageId);
            if (target == null)
            {
                target = new ProductStock { ProductId = model.ProductId, ProductStorageId = model.ToProductStorageId, CorporationId = user.CorporationId.Value };
                _context.ProductStocks.Add(target);
            }
            decimal targetBefore = target.Stock;
            target.AddStock(model.Quantity);
            _context.InventoryMovements.Add(BuildMovement(user, InventoryMovementType.TransferIn, model.ProductId,
                model.ToProductStorageId, model.Quantity, targetBefore, target.Stock, reason, number, responsible));

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(output.InventoryMovementId);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Guid>(exception);
        }
    }

    public async Task<ActionResponse<Guid>> WriteOffAsync(InventoryWriteOffDTO model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            // Validacion de la solicitud
            if (model.Quantity <= 0) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_QuantityRequired)]);
            if (!ResponsibleIsValid(model.ResponsibleName)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_ResponsibleRequired)]);
            if (string.IsNullOrWhiteSpace(model.Reason)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_ReasonRequired)]);
            if (!await IsValidAsync(model.ProductId, model.ProductStorageId, user.CorporationId!.Value)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_InvalidProduct)]);

            if (!await IsInCurrentWorkshopAsync(model.ProductStorageId, user)) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_SelectStorageError)]);

            // El stock debe existir y ser suficiente
            ProductStock? stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.ProductStorageId);
            if (stock == null) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_NoStock)]);
            if (stock.Stock < model.Quantity) return await FailRollbackAsync<Guid>(_localizer[nameof(Resource.Inv_NotEnoughStock), stock.Stock, model.Quantity]);

            // Salida por baja de inventario
            decimal before = stock.Stock;
            stock.ReduceStock(model.Quantity);
            int number = await _registers.GetNextNumberAsync(RegisterNumberType.StockRemoval, user.CorporationId.Value);
            InventoryMovement movement = BuildMovement(user, InventoryMovementType.ManualAdjustment, model.ProductId,
                model.ProductStorageId, -model.Quantity, before, stock.Stock, model.Reason!.Trim(), number, model.ResponsibleName!.Trim());
            _context.InventoryMovements.Add(movement);

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(movement.InventoryMovementId);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Guid>(exception);
        }
    }

    // Construye un movimiento de inventario auditado con el usuario que lo ejecuta.
    private static InventoryMovement BuildMovement(User user, InventoryMovementType type, Guid productId,
        Guid storageId, decimal quantity, decimal stockBefore, decimal stockAfter, string reason, int number, string responsible)
    {
        return new InventoryMovement
        {
            MovementType = type,
            ProductId = productId,
            ProductStorageId = storageId,
            Quantity = quantity,
            StockBefore = stockBefore,
            StockAfter = stockAfter,
            Reason = reason,
            DocumentNumber = number,
            ResponsibleName = responsible,
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        };
    }

    private static bool ResponsibleIsValid(string? name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 100;

    private async Task<ActionResponse<T>> FailRollbackAsync<T>(string message)
    {
        await _transaction.RollbackTransactionAsync();
        return Fail<T>(message);
    }

    private async Task<bool> IsValidAsync(Guid productId, Guid storageId, int corporationId)
    {
        bool product = await _context.Products.AnyAsync(item => item.ProductId == productId && item.CorporationId == corporationId && item.Active);
        bool storage = await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == storageId && item.CorporationId == corporationId && item.Active);
        return product && storage;
    }

    private async Task<bool> StorageIsValidAsync(Guid storageId, int corporationId)
    {
        return await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == storageId && item.CorporationId == corporationId && item.Active);
    }

    private async Task<bool> IsInWorkshopAsync(Guid storageId, User user)
    {
        Guid? workshopId = await _workshops.LimitIdAsync(user);

        return workshopId == null
            || await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == storageId && item.WorkshopId == workshopId);
    }

    //La baja se hace en el taller sobre el que se trabaja, tambien el administrador
    private async Task<bool> IsInCurrentWorkshopAsync(Guid storageId, User user)
    {
        Guid? workshopId = await _workshops.CurrentIdAsync(user);

        return workshopId == null
            || await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == storageId && item.WorkshopId == workshopId);
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
