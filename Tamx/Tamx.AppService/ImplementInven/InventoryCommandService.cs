using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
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

    public InventoryCommandService(DataContext context, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors)
    {
        _context = context;
        _transaction = transaction;
        _users = users;
        _errors = errors;
    }

    public async Task<ActionResponse<bool>> TransferAsync(InventoryTransferDTO model, string username)
    {
        // Validacion de usuario y tenant
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<bool>("No se pudo validar la corporacion del usuario.");

        // Validacion de la solicitud
        if (model.Quantity <= 0) return Fail<bool>("La cantidad a trasladar debe ser mayor que cero.");
        if (model.FromProductStorageId == model.ToProductStorageId) return Fail<bool>("La bodega de origen y la de destino deben ser diferentes.");
        if (!await IsValidAsync(model.ProductId, model.FromProductStorageId, user.CorporationId!.Value)) return Fail<bool>("El producto o la bodega de origen no son validos.");
        if (!await StorageIsValidAsync(model.ToProductStorageId, user.CorporationId.Value)) return Fail<bool>("La bodega de destino no es valida.");

        // El stock de origen debe existir y ser suficiente
        ProductStock? source = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.FromProductStorageId);
        if (source == null) return Fail<bool>("El producto no tiene inventario en la bodega de origen.");
        if (source.Stock < model.Quantity) return Fail<bool>($"Inventario insuficiente. Disponible: {source.Stock:N2}; requerido: {model.Quantity:N2}.");

        string reason = string.IsNullOrWhiteSpace(model.Reason) ? "Traslado entre bodegas." : model.Reason!.Trim();

        await _transaction.BeginTransactionAsync();
        try
        {
            // Salida de la bodega de origen
            decimal sourceBefore = source.Stock;
            source.ReduceStock(model.Quantity);
            _context.InventoryMovements.Add(BuildMovement(user, InventoryMovementType.TransferOut, model.ProductId,
                model.FromProductStorageId, -model.Quantity, sourceBefore, source.Stock, reason));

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
                model.ToProductStorageId, model.Quantity, targetBefore, target.Stock, reason));

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<bool>> WriteOffAsync(InventoryWriteOffDTO model, string username)
    {
        // Validacion de usuario y tenant
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<bool>("No se pudo validar la corporacion del usuario.");

        // Validacion de la solicitud
        if (model.Quantity <= 0) return Fail<bool>("La cantidad a dar de baja debe ser mayor que cero.");
        if (string.IsNullOrWhiteSpace(model.Reason)) return Fail<bool>("Debe indicar el motivo de la baja.");
        if (!await IsValidAsync(model.ProductId, model.ProductStorageId, user.CorporationId!.Value)) return Fail<bool>("El producto o la bodega no son validos.");

        // El stock debe existir y ser suficiente
        ProductStock? stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.ProductStorageId);
        if (stock == null) return Fail<bool>("El producto no tiene inventario en la bodega seleccionada.");
        if (stock.Stock < model.Quantity) return Fail<bool>($"Inventario insuficiente. Disponible: {stock.Stock:N2}; requerido: {model.Quantity:N2}.");

        await _transaction.BeginTransactionAsync();
        try
        {
            // Salida por baja de inventario
            decimal before = stock.Stock;
            stock.ReduceStock(model.Quantity);
            _context.InventoryMovements.Add(BuildMovement(user, InventoryMovementType.ManualAdjustment, model.ProductId,
                model.ProductStorageId, -model.Quantity, before, stock.Stock, model.Reason!.Trim()));

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    // Construye un movimiento de inventario auditado con el usuario que lo ejecuta.
    private static InventoryMovement BuildMovement(User user, InventoryMovementType type, Guid productId,
        Guid storageId, decimal quantity, decimal stockBefore, decimal stockAfter, string reason)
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
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        };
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

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
