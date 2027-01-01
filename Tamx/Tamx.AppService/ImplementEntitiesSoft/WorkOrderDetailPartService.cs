using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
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

    public async Task<ActionResponse<PartEditDTO>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<PartEditDTO>(nameof(Resource.Generic_AuthIdFail));

            var part = await _context.WorkOrderDetailParts
                .AsNoTracking()
                .Include(item => item.Product)
                .Include(item => item.ProductStorage)
                .Include(item => item.WorkOrder)
                .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == id && item.CorporationId == user.CorporationId);
            if (part?.WorkOrder == null) return Fail<PartEditDTO>(nameof(Resource.Generic_IdNotFound));

            var storages = await StoragesAsync(part.ProductId, part.WorkOrder.WorkshopId, user.CorporationId!.Value);

            //Lo que ya tiene cargado esta linea tambien cuenta como disponible en su bodega
            var current = storages.FirstOrDefault(item => item.Value == part.ProductStorageId);
            if (current == null)
            {
                current = new PartStorageDTO { Value = part.ProductStorageId, Name = part.ProductStorage!.StorageName };
                storages.Add(current);
            }
            current.Stock += part.Quantity;

            foreach (var storage in storages)
            {
                storage.Name = $"{storage.Name} · {storage.Stock:0.##}";
            }

            //El precio 0 conserva el que se cobro al cargarlo
            List<IntItemModel> prices = PriceList(part.Product!);
            prices.Insert(0, new IntItemModel { Value = 0, Name = $"{_localizer[nameof(Resource.Part_CurrentPrice)]} · {part.UnitPrice:N2}" });

            return Success(new PartEditDTO
            {
                WorkOrderDetailPartId = part.WorkOrderDetailPartId,
                ProductId = part.ProductId,
                Name = part.Product!.Name,
                ProductStorageId = part.ProductStorageId,
                Quantity = part.Quantity,
                PriceLevel = 0,
                Storages = storages,
                Prices = prices
            });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PartEditDTO>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetailPart>> AddAsync(WorkOrderDetailPart model, string username)
    {
        var user = await GetCorporateUserAsync(username);
        if (user == null)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_AuthIdFail));

        var order = await GetEditableOrderAsync(model.WorkOrderId, user.CorporationId!.Value);
        if (order == null || !await IsValidAsync(model, user.CorporationId.Value))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));
        if (!await IsInWorkshopAsync(model.ProductStorageId, order.WorkshopId))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Part_OtherWorkshop));

        bool alreadyExists = await _context.WorkOrderDetailParts.AnyAsync(item =>
            item.CorporationId == user.CorporationId && item.WorkOrderId == model.WorkOrderId
            && item.ProductId == model.ProductId && item.ProductStorageId == model.ProductStorageId);
        if (alreadyExists)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Part_AlreadyAdded));

        await _transaction.BeginTransactionAsync();
        try
        {
            await SetSnapshotAsync(model, user.CorporationId.Value);
            // El movimiento de inventario necesita el identificador definitivo
            // antes de persistirse, para conservar la trazabilidad uno a uno.
            model.WorkOrderDetailPartId = Guid.NewGuid();
            model.CorporationId = user.CorporationId.Value;
            model.WorkOrderDetailId = null;
            _context.WorkOrderDetailParts.Add(model);
            string? error = await ReduceStockAsync(model, user);
            if (error != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetailPart> { WasSuccess = false, Message = error };
            }
            await _transaction.SaveChangesAsync();
            await RecalculateOrderTotalAsync(order);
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

        var current = await _context.WorkOrderDetailParts.Include(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == model.WorkOrderDetailPartId && item.CorporationId == corporationId);
        if (current?.WorkOrder == null || !IsEditable(current.WorkOrder)
            || !await IsValidAsync(model, corporationId))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Generic_InvalidModel));

        bool duplicateExists = await _context.WorkOrderDetailParts.AnyAsync(item =>
            item.CorporationId == corporationId
            && item.WorkOrderId == current.WorkOrderId
            && item.ProductId == model.ProductId
            && item.ProductStorageId == model.ProductStorageId
            && item.WorkOrderDetailPartId != current.WorkOrderDetailPartId);

        if (duplicateExists)
            return Fail<WorkOrderDetailPart>(nameof(Resource.Part_AlreadyAdded));
        if (current.ProductStorageId != model.ProductStorageId
            && !await IsInWorkshopAsync(model.ProductStorageId, current.WorkOrder.WorkshopId))
            return Fail<WorkOrderDetailPart>(nameof(Resource.Part_OtherWorkshop));

        await _transaction.BeginTransactionAsync();
        try
        {
            await RestoreStockAsync(current, user);
            current.ProductId = model.ProductId;
            current.ProductStorageId = model.ProductStorageId;
            current.Quantity = model.Quantity;
            current.PriceLevel = model.PriceLevel;
            await SetSnapshotAsync(current, corporationId);
            string? error = await ReduceStockAsync(current, user);
            if (error != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<WorkOrderDetailPart> { WasSuccess = false, Message = error };
            }
            await _transaction.SaveChangesAsync();
            await RecalculateOrderTotalAsync(current.WorkOrder);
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

        var current = await _context.WorkOrderDetailParts.Include(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == id && item.CorporationId == user.CorporationId);
        if (current?.WorkOrder == null || !IsEditable(current.WorkOrder))
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        await _transaction.BeginTransactionAsync();
        try
        {
            await RestoreStockAsync(current, user);
            _context.WorkOrderDetailParts.Remove(current);
            await _transaction.SaveChangesAsync();
            await RecalculateOrderTotalAsync(current.WorkOrder);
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

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ProductsAsync(string? filter, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            string text = filter?.Trim() ?? string.Empty;
            List<GuidItemModel> list = await _context.Products
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.Active && item.Name.Contains(text))
                .OrderBy(item => item.Name)
                .Take(20)
                .Select(item => new GuidItemModel { Value = item.ProductId, Name = item.Name })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    //Existencias del repuesto en las bodegas del taller de la orden, y sus tres precios
    public async Task<ActionResponse<PartAvailabilityDTO>> GetAvailabilityAsync(Guid workOrderId, Guid productId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<PartAvailabilityDTO>(nameof(Resource.Generic_AuthIdFail));

            var order = await GetEditableOrderAsync(workOrderId, user.CorporationId!.Value);
            var product = await _context.Products
                .AsNoTracking()
                .Include(item => item.Tax)
                .FirstOrDefaultAsync(item => item.ProductId == productId && item.CorporationId == user.CorporationId);
            if (order == null || product == null) return Fail<PartAvailabilityDTO>(nameof(Resource.Generic_IdNotFound));

            Guid? workshopId = order.WorkshopId;

            var stocks = await _context.ProductStocks
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.ProductId == productId
                    && item.Stock > 0 && item.ProductStorage!.Active)
                .Select(item => new
                {
                    item.ProductStorageId,
                    item.ProductStorage!.StorageName,
                    item.ProductStorage.WorkshopId,
                    item.Stock
                })
                .ToListAsync();

            var here = stocks
                .Where(item => workshopId == null || item.WorkshopId == workshopId)
                .OrderBy(item => item.StorageName)
                .ToList();

            PartAvailabilityDTO result = new()
            {
                Storages = here
                    .Select(item => new PartStorageDTO { Value = item.ProductStorageId, Name = $"{item.StorageName} · {item.Stock:0.##}", Stock = item.Stock })
                    .ToList(),
                Prices = PriceList(product),
                UnitTotals = UnitTotals(product)
            };

            if (here.Count == 0)
            {
                string others = string.Join(", ", stocks.Select(item => $"{item.StorageName} ({item.Stock:0.##})"));
                result.Warning = others.Length == 0
                    ? _localizer[nameof(Resource.Part_NoStockAnywhere)]
                    : _localizer[nameof(Resource.Part_NoStockHere), others];
            }

            return Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PartAvailabilityDTO>(exception);
        }
    }

    //Sube o baja la cantidad conservando el precio con que se cargo; la diferencia sale o vuelve al inventario
    public async Task<ActionResponse<bool>> ChangeQuantityAsync(Guid id, int change, string username)
    {
        var user = await GetCorporateUserAsync(username);
        if (user == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

        await _transaction.BeginTransactionAsync();
        try
        {
            var current = await _context.WorkOrderDetailParts
                .Include(item => item.WorkOrder)
                .FirstOrDefaultAsync(item => item.WorkOrderDetailPartId == id && item.CorporationId == user.CorporationId);

            decimal quantity = (current?.Quantity ?? 0) + change;
            if (current?.WorkOrder == null || !IsEditable(current.WorkOrder) || quantity <= 0)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<bool>(nameof(Resource.Generic_InvalidModel));
            }

            await RestoreStockAsync(current, user);
            current.Quantity = quantity;

            string? error = await ReduceStockAsync(current, user);
            if (error != null)
            {
                await _transaction.RollbackTransactionAsync();
                return new ActionResponse<bool> { WasSuccess = false, Message = error };
            }

            await _transaction.SaveChangesAsync();
            await RecalculateOrderTotalAsync(current.WorkOrder);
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

    private async Task<bool> IsInWorkshopAsync(Guid storageId, Guid? workshopId)
    {
        return workshopId == null
            || await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == storageId && item.WorkshopId == workshopId);
    }

    private async Task<WorkOrder?> GetEditableOrderAsync(Guid? id, int corporationId)
    {
        return await _context.WorkOrders
            .FirstOrDefaultAsync(item => item.WorkOrderId == id && item.CorporationId == corporationId
                && item.Status != WorkOrderStatus.Done && item.Status != WorkOrderStatus.Cancelled);
    }

    private async Task<List<PartStorageDTO>> StoragesAsync(Guid productId, Guid? workshopId, int corporationId)
    {
        return await _context.ProductStocks
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId && item.ProductId == productId
                && item.Stock > 0 && item.ProductStorage!.Active
                && (workshopId == null || item.ProductStorage.WorkshopId == workshopId))
            .OrderBy(item => item.ProductStorage!.StorageName)
            .Select(item => new PartStorageDTO { Value = item.ProductStorageId, Name = item.ProductStorage!.StorageName, Stock = item.Stock })
            .ToListAsync();
    }

    private static List<IntItemModel> PriceList(Product product) =>
    [
        new IntItemModel { Value = 1, Name = $"1 · {product.Price:N2}" },
        new IntItemModel { Value = 2, Name = $"2 · {product.Price2:N2}" },
        new IntItemModel { Value = 3, Name = $"3 · {product.Price3:N2}" }
    ];

    private static List<decimal> UnitTotals(Product product)
    {
        decimal factor = 1 + (product.Tax?.Rate ?? 0) / 100;

        return [product.Price * factor, product.Price2 * factor, product.Price3 * factor];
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

        // El nivel 0 conserva el precio con que se cargo
        if (model.PriceLevel == 0) return;

        // Se congela el precio segun el nivel elegido (1=Price, 2=Price2, 3=Price3).
        model.UnitPrice = model.PriceLevel switch
        {
            2 => product.Price2,
            3 => product.Price3,
            _ => product.Price
        };
        model.TaxRate = product.Tax?.Rate ?? 0;
    }

    private async Task<string?> ReduceStockAsync(WorkOrderDetailPart part, User user)
    {
        var stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId
            && item.ProductId == part.ProductId && item.ProductStorageId == part.ProductStorageId);
        if (stock == null)
            return _localizer[nameof(Resource.Inv_NoStock)];
        if (stock.Stock < part.Quantity)
            return _localizer[nameof(Resource.Inv_NotEnoughStock), stock.Stock, part.Quantity];

        decimal before = stock.Stock;
        stock.ReduceStock(part.Quantity);
        _context.InventoryMovements.Add(new InventoryMovement
        {
            InventoryMovementId = Guid.Empty,
            MovementType = InventoryMovementType.WorkOrderConsumption,
            ProductId = part.ProductId,
            ProductStorageId = part.ProductStorageId,
            WorkOrderId = part.WorkOrderId,
            WorkOrderDetailPartId = part.WorkOrderDetailPartId,
            Quantity = -part.Quantity,
            StockBefore = before,
            StockAfter = stock.Stock,
            Reason = "Consumo de producto en orden de trabajo.",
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
        decimal parts = await _context.WorkOrderDetailParts.Where(item => item.WorkOrderId == order.WorkOrderId)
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
