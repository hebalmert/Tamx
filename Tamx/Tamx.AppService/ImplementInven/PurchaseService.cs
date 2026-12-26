using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementInven;

public class PurchaseService : IPurchaseService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;

    public PurchaseService(DataContext context, IHttpContextAccessor httpContextAccessor, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
    }

    public async Task<ActionResponse<IEnumerable<Purchase>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<Purchase>>("No se pudo validar la corporacion del usuario.");

            var query = _context.Purchases.AsNoTracking()
                .Include(item => item.ProductStorage)
                .Include(item => item.Details)
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item => item.SupplierName.Contains(filter) || item.PurchaseNumber.ToString().Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<Purchase> result = await query.OrderByDescending(item => item.PurchaseNumber).Paginate(pagination).ToListAsync();
            return Success<IEnumerable<Purchase>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Purchase>>(exception);
        }
    }

    public async Task<ActionResponse<Purchase>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<Purchase>("No se pudo validar la corporacion del usuario.");

            Purchase? result = await _context.Purchases.AsNoTracking()
                .Include(item => item.ProductStorage)
                .Include(item => item.Details!).ThenInclude(item => item.Product)
                .FirstOrDefaultAsync(item => item.PurchaseId == id && item.CorporationId == user.CorporationId);
            return result == null ? Fail<Purchase>("Compra no encontrada.") : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    public async Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username)
    {
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<Purchase>("No se pudo validar la corporacion del usuario.");
        if (string.IsNullOrWhiteSpace(model.SupplierName) || model.ProductStorageId == Guid.Empty) return Fail<Purchase>("Proveedor y bodega son obligatorios.");

        try
        {
            int corporationId = user.CorporationId!.Value;
            bool storageExists = await _context.ProductStorages.AnyAsync(item => item.ProductStorageId == model.ProductStorageId && item.CorporationId == corporationId && item.Active);
            if (!storageExists) return Fail<Purchase>("La bodega seleccionada no es valida.");

            await _transaction.BeginTransactionAsync();
            model.SupplierName = model.SupplierName.Trim();
            model.InvoiceNumber = string.IsNullOrWhiteSpace(model.InvoiceNumber) ? null : model.InvoiceNumber.Trim();
            model.CorporationId = corporationId;
            model.Status = PurchaseStatus.Draft;
            model.PurchaseDate = model.PurchaseDate == default ? DateTime.UtcNow : model.PurchaseDate;
            model.PurchaseNumber = (await _context.Purchases.Where(item => item.CorporationId == corporationId).MaxAsync(item => (int?)item.PurchaseNumber) ?? 0) + 1;
            _context.Purchases.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    public async Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username)
    {
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<PurchaseDetail>("No se pudo validar la corporacion del usuario.");
        if (model.ProductId == Guid.Empty || model.Quantity <= 0 || model.UnitCost < 0) return Fail<PurchaseDetail>("El producto, cantidad y costo son obligatorios.");

        try
        {
            int corporationId = user.CorporationId!.Value;
            Purchase? purchase = await _context.Purchases.FirstOrDefaultAsync(item => item.PurchaseId == model.PurchaseId && item.CorporationId == corporationId);
            if (purchase == null || purchase.Status != PurchaseStatus.Draft) return Fail<PurchaseDetail>("La compra no esta disponible para agregar productos.");
            Product? product = await _context.Products.Include(item => item.Tax).FirstOrDefaultAsync(item => item.ProductId == model.ProductId && item.CorporationId == corporationId);
            if (product == null) return Fail<PurchaseDetail>("El producto seleccionado no es valido.");

            await _transaction.BeginTransactionAsync();
            PurchaseDetail? current = await _context.PurchaseDetails.FirstOrDefaultAsync(item => item.PurchaseId == model.PurchaseId && item.ProductId == model.ProductId);
            if (current == null)
            {
                model.CorporationId = corporationId;
                model.TaxRate = product.Tax?.Rate ?? 0;
                _context.PurchaseDetails.Add(model);
                current = model;
            }
            else
            {
                current.Quantity += model.Quantity;
                current.UnitCost = model.UnitCost;
                current.TaxRate = product.Tax?.Rate ?? 0;
            }
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<PurchaseDetail>(exception);
        }
    }

    public async Task<ActionResponse<Purchase>> CompleteAsync(Guid id, bool updatePrices, string username)
    {
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<Purchase>("No se pudo validar la corporacion del usuario.");

        try
        {
            int corporationId = user.CorporationId!.Value;
            await _transaction.BeginTransactionAsync();
            Purchase? purchase = await _context.Purchases.Include(item => item.Details!).FirstOrDefaultAsync(item => item.PurchaseId == id && item.CorporationId == corporationId);
            if (purchase == null || purchase.Status != PurchaseStatus.Draft)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<Purchase>("La compra no esta disponible para cierre.");
            }

            if (purchase.Details == null || purchase.Details.Count == 0)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<Purchase>("Agregue al menos un producto antes de cerrar la compra.");
            }

            foreach (PurchaseDetail detail in purchase.Details)
            {
                Product? product = await _context.Products.FirstOrDefaultAsync(item => item.ProductId == detail.ProductId && item.CorporationId == corporationId);
                if (product == null)
                {
                    await _transaction.RollbackTransactionAsync();
                    return Fail<Purchase>("Uno de los productos de la compra no es valido.");
                }
                ProductStock? stock = await _context.ProductStocks.FirstOrDefaultAsync(item => item.CorporationId == corporationId && item.ProductId == detail.ProductId && item.ProductStorageId == purchase.ProductStorageId);
                if (stock == null)
                {
                    stock = new ProductStock { ProductId = detail.ProductId, ProductStorageId = purchase.ProductStorageId, CorporationId = corporationId };
                    _context.ProductStocks.Add(stock);
                }
                decimal before = stock.Stock;
                stock.AddStock(detail.Quantity);
                //El costo del producto queda con impuesto incluido
                ApplyNewCost(product, Math.Round(detail.UnitCost * (1 + detail.TaxRate / 100), 2), updatePrices);
                _context.InventoryMovements.Add(new InventoryMovement
                {
                    InventoryMovementId = Guid.NewGuid(), MovementType = InventoryMovementType.Purchase, ProductId = detail.ProductId,
                    ProductStorageId = purchase.ProductStorageId, Quantity = detail.Quantity, StockBefore = before, StockAfter = stock.Stock,
                    Reason = $"Entrada por compra #{purchase.PurchaseNumber}", DateCreated = DateTime.UtcNow, UserId = user.Id,
                    UserByName = $"{user.FirstName} {user.LastName}".Trim(), CorporationId = corporationId
                });
            }
            purchase.Status = PurchaseStatus.Completed;
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(purchase);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    //Cambia el costo del producto y, si el usuario lo pidio, sus precios con la ganancia guardada.
    //Un producto sin ganancia guardada la toma de su costo y precio anteriores.
    private static void ApplyNewCost(Product product, decimal newCost, bool updatePrices)
    {
        product.Gain1 ??= ProfitMargin.Percent(product.Cost, product.Price);
        product.Gain2 ??= ProfitMargin.Percent(product.Cost, product.Price2);
        product.Gain3 ??= ProfitMargin.Percent(product.Cost, product.Price3);
        product.Cost = newCost;

        if (!updatePrices) return;

        if (product.Gain1 != null) product.Price = ProfitMargin.Price(newCost, product.Gain1.Value);
        if (product.Gain2 != null) product.Price2 = ProfitMargin.Price(newCost, product.Gain2.Value);
        if (product.Gain3 != null) product.Price3 = ProfitMargin.Price(newCost, product.Gain3.Value);
    }

    public async Task<ActionResponse<Purchase>> CancelAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<Purchase>("No se pudo validar la corporacion del usuario.");
            Purchase? purchase = await _context.Purchases.FirstOrDefaultAsync(item => item.PurchaseId == id && item.CorporationId == user.CorporationId);
            if (purchase == null || purchase.Status != PurchaseStatus.Draft) return Fail<Purchase>("Solo se pueden cancelar compras en borrador.");
            purchase.Status = PurchaseStatus.Cancelled;
            await _transaction.SaveChangesAsync();
            return Success(purchase);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
