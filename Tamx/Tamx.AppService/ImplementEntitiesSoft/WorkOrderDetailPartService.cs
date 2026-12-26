using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class WorkOrderDetailPartService : IWorkOrderDetailPartService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IFileStorage _files;
    private readonly ImgSetting _images;

    public WorkOrderDetailPartService(DataContext context, ITransactionManager transaction,
        IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer,
        IFileStorage files, IOptions<ImgSetting> images)
    {
        _context = context;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _files = files;
        _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderDetailPart>>> GetAsync(Guid workOrderDetailId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null)
                return Fail<IEnumerable<WorkOrderDetailPart>>(nameof(Resource.Generic_AuthIdFail));

            var parts = await _context.WorkOrderDetailParts.AsNoTracking()
                .Include(item => item.Product)
                .Include(item => item.ProductStorage)
                .Where(item => item.WorkOrderDetailId == workOrderDetailId && item.CorporationId == user.CorporationId)
                .OrderBy(item => item.Product!.Name)
                .ToListAsync();

            // Se resuelve la foto de cada repuesto (son pocos por servicio) para identificarlo en la tabla.
            foreach (var part in parts)
            {
                if (part.Product != null)
                {
                    part.Product.ImageFullPath1 = string.IsNullOrWhiteSpace(part.Product.Imagen1)
                        ? _images.ImgNoImage
                        : await _files.GetBlobSasUrlAsync(part.Product.Imagen1, _images.ImgProduct, TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
                }
            }

            return Success<IEnumerable<WorkOrderDetailPart>>(parts);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderDetailPart>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetailPart>> AddAsync(WorkOrderDetailPart model, string username)
    {
        var user = await GetCorporateUserAsync(username);
        if (user == null)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_AuthIdFail));

        var detail = await GetEditableDetailAsync(model.WorkOrderDetailId, user.CorporationId!.Value);
        if (detail == null || !await IsValidAsync(model, user.CorporationId.Value))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));

        bool alreadyExists = await _context.WorkOrderDetailParts.AnyAsync(item =>
            item.CorporationId == user.CorporationId && item.WorkOrderDetailId == model.WorkOrderDetailId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.ProductStorageId);
        if (alreadyExists)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));

        await _transaction.BeginTransactionAsync();
        try
        {
            await SetSnapshotAsync(model, user.CorporationId.Value);
            // El movimiento de inventario necesita el identificador definitivo
            // antes de persistirse, para conservar la trazabilidad uno a uno.
            model.WorkOrderDetailPartId = Guid.NewGuid();
            model.CorporationId = user.CorporationId.Value;
            _context.WorkOrderDetailParts.Add(model);
            string? error = await ReduceStockAsync(model, detail, user);
            if (error != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetailPart> { WasSuccess = false, Message = error };
            }
            await RecalculateOrderTotalAsync(detail.WorkOrder!);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderDetailPart>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetailPart>> UpdateAsync(WorkOrderDetailPart model, string username)
    {
        var user = await GetCorporateUserAsync(username);
        if (user == null)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_AuthIdFail));
        int corporationId = user.CorporationId!.Value;

        var current = await _context.WorkOrderDetailParts.Include(item => item.WorkOrderDetail!).ThenInclude(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == model.WorkOrderDetailPartId && item.CorporationId == corporationId);
        if (current?.WorkOrderDetail?.WorkOrder == null || !IsEditable(current.WorkOrderDetail.WorkOrder)
            || !await IsValidAsync(model, corporationId))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));

        bool duplicateExists = await _context.WorkOrderDetailParts.AnyAsync(item =>
            item.CorporationId == corporationId
            && item.WorkOrderDetailId == current.WorkOrderDetailId
            && item.ProductId == model.ProductId
            && item.ProductStorageId == model.ProductStorageId
            && item.WorkOrderDetailPartId != current.WorkOrderDetailPartId);

        if (duplicateExists)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));

        await _transaction.BeginTransactionAsync();
        try
        {
            await RestoreStockAsync(current, user);
            current.ProductId = model.ProductId;
            current.ProductStorageId = model.ProductStorageId;
            current.Quantity = model.Quantity;
            await SetSnapshotAsync(current, corporationId);
            string? error = await ReduceStockAsync(current, current.WorkOrderDetail, user);
            if (error != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetailPart> { WasSuccess = false, Message = error };
            }
            await RecalculateOrderTotalAsync(current.WorkOrderDetail.WorkOrder);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderDetailPart>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);
        if (user == null)
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

        var current = await _context.WorkOrderDetailParts.Include(item => item.WorkOrderDetail!).ThenInclude(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == id && item.CorporationId == user.CorporationId);
        if (current?.WorkOrderDetail?.WorkOrder == null || !IsEditable(current.WorkOrderDetail.WorkOrder))
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        await _transaction.BeginTransactionAsync();
        try
        {
            await RestoreStockAsync(current, user);
            _context.WorkOrderDetailParts.Remove(current);
            await RecalculateOrderTotalAsync(current.WorkOrderDetail.WorkOrder);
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

    private async Task<WorkOrderDetail?> GetEditableDetailAsync(Guid id, int corporationId)
    {
        return await _context.WorkOrderDetails.Include(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailId == id && item.CorporationId == corporationId
                && item.WorkOrder != null && item.WorkOrder.Status != WorkOrderStatus.Done
                && item.WorkOrder.Status != WorkOrderStatus.Cancelled);
    }

    private async Task<bool> IsValidAsync(WorkOrderDetailPart model, int corporationId)
    {
        if (model.Quantity <= 0)
            return false;
        bool product = await _context.Products.AnyAsync(item => item.ProductId == model.ProductId && item.CorporationId == corporationId && item.Active);
        bool storage = await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == model.ProductStorageId && item.CorporationId == corporationId && item.Active);
        return product && storage;
    }

    private async Task SetSnapshotAsync(WorkOrderDetailPart model, int corporationId)
    {
        var product = await _context.Products.Include(item => item.Tax)
            .FirstAsync(item => item.ProductId == model.ProductId && item.CorporationId == corporationId);

        // Se congela el precio segun el nivel elegido (1=Price, 2=Price2, 3=Price3).
        model.UnitPrice = model.PriceLevel switch
        {
            2 => product.Price2,
            3 => product.Price3,
            _ => product.Price
        };
        model.TaxRate = product.Tax?.Rate ?? 0;
    }

    private async Task<string?> ReduceStockAsync(WorkOrderDetailPart part, WorkOrderDetail detail, User user)
    {
        var stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == part.ProductId && item.ProductStorageId == part.ProductStorageId);
        if (stock == null)
            return "El repuesto no tiene inventario disponible en la bodega seleccionada.";
        if (stock.Stock < part.Quantity)
            return $"Inventario insuficiente. Disponible: {stock.Stock:N2}; requerido: {part.Quantity:N2}.";

        decimal before = stock.Stock;
        stock.ReduceStock(part.Quantity);
        _context.InventoryMovements.Add(new InventoryMovement
        {
            InventoryMovementId = Guid.Empty,
            MovementType = InventoryMovementType.WorkOrderConsumption,
            ProductId = part.ProductId,
            ProductStorageId = part.ProductStorageId,
            WorkOrderId = detail.WorkOrderId,
            WorkOrderDetailId = detail.WorkOrderDetailId,
            WorkOrderDetailPartId = part.WorkOrderDetailPartId,
            Quantity = -part.Quantity,
            StockBefore = before,
            StockAfter = stock.Stock,
            Reason = "Consumo de repuesto por ítem de orden de trabajo.",
            DateCreated = DateTime.UtcNow,
            UserId = user.Id,
            UserByName = $"{user.FirstName} {user.LastName}".Trim(),
            CorporationId = user.CorporationId!.Value
        });
        return null;
    }

    private async Task RestoreStockAsync(WorkOrderDetailPart part, User user)
    {
        var movements = await _context.InventoryMovements.Where(item => item.CorporationId == user.CorporationId
            && item.WorkOrderDetailPartId == part.WorkOrderDetailPartId
            && item.MovementType == InventoryMovementType.WorkOrderConsumption).ToListAsync();
        foreach (var movement in movements)
        {
            var stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
                && item.ProductId == movement.ProductId && item.ProductStorageId == movement.ProductStorageId);
            stock?.AddStock(Math.Abs(movement.Quantity));
        }
        _context.InventoryMovements.RemoveRange(movements);
    }

    private async Task RecalculateOrderTotalAsync(WorkOrder order)
    {
        decimal services = await _context.WorkOrderDetails.Where(item => item.WorkOrderId == order.WorkOrderId)
            .SumAsync(item => item.Quantity * item.UnitPrice * (1 + item.TaxRate / 100)
                + (item.ProductId.HasValue ? item.ProductQuantity * item.ProductUnitPrice * (1 + item.ProductTaxRate / 100) : 0));
        decimal parts = await _context.WorkOrderDetailParts.Where(item => item.WorkOrderDetail!.WorkOrderId == order.WorkOrderId)
            .SumAsync(item => item.Quantity * item.UnitPrice * (1 + item.TaxRate / 100));
        order.Total = decimal.Round(services + parts, 2);
    }

    private static bool IsEditable(WorkOrder order) => order.Status is not WorkOrderStatus.Done and not WorkOrderStatus.Cancelled;

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
