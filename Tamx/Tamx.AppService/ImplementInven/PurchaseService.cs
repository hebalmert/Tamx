using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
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
    private readonly IStringLocalizer _localizer;

    private readonly IWorkshopContext _workshops;
    public PurchaseService(DataContext context, IHttpContextAccessor httpContextAccessor, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer, IWorkshopContext workshops)
    {
        _workshops = workshops;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<PurchaseListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<PurchaseListDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var query = _context.Purchases
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            Guid? workshopId = await _workshops.CurrentIdAsync(user);
            if (workshopId != null) query = query.Where(item => item.ProductStorage!.WorkshopId == workshopId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item => item.SupplierName.Contains(filter) || item.InvoiceNumber!.Contains(filter) || item.PurchaseNumber.ToString().Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<PurchaseListDTO> result = await query
                .OrderByDescending(item => item.PurchaseNumber)
                .Paginate(pagination)
                .Select(item => new PurchaseListDTO
                {
                    PurchaseId = item.PurchaseId,
                    PurchaseNumber = item.PurchaseNumber,
                    PurchaseDate = item.PurchaseDate,
                    SupplierName = item.SupplierName,
                    InvoiceNumber = item.InvoiceNumber,
                    StorageName = item.ProductStorage!.StorageName,
                    Status = item.Status,
                    Total = item.Details!.Sum(detail => detail.Quantity * detail.UnitCost + Math.Round(detail.Quantity * detail.UnitCost * detail.TaxRate / 100, 2))
                })
                .ToListAsync();
            return Success<IEnumerable<PurchaseListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PurchaseListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<Purchase>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<Purchase>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Purchase? result = await _context.Purchases.AsNoTracking()
                .Include(item => item.ProductStorage)
                .Include(item => item.Details!).ThenInclude(item => item.Product)
                .FirstOrDefaultAsync(item => item.PurchaseId == id && item.CorporationId == user.CorporationId);
            return result == null ? Fail<Purchase>(_localizer[nameof(Resource.Generic_IdNotFound)]) : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Guid? workshopId = await _workshops.CurrentIdAsync(user);

            List<GuidItemModel> list = await _context.ProductStorages
                .AsNoTracking()
                .Where(storage => storage.CorporationId == user.CorporationId && storage.Active
                    && (workshopId == null || storage.WorkshopId == workshopId))
                .OrderBy(storage => storage.StorageName)
                .Select(storage => new GuidItemModel { Value = storage.ProductStorageId, Name = storage.StorageName })
                .ToListAsync();

            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Storage)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<Purchase>> AddAsync(Purchase model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Purchase>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            model.CorporationId = user.CorporationId!.Value;
            string? error = await PrepareHeaderAsync(model, await _workshops.CurrentIdAsync(user));
            if (error != null) return await FailRollbackAsync<Purchase>(error);

            model.Status = PurchaseStatus.Draft;
            model.Details = null;
            model.Supplier = null;
            model.ProductStorage = null;
            model.PurchaseNumber = (await _context.Purchases
                .Where(item => item.CorporationId == model.CorporationId)
                .MaxAsync(item => (int?)item.PurchaseNumber) ?? 0) + 1;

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

    public async Task<ActionResponse<Purchase>> UpdateAsync(Purchase model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<Purchase>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Purchase? current = await FindDraftAsync(model.PurchaseId, user.CorporationId!.Value);
            if (current == null) return await FailRollbackAsync<Purchase>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);

            model.CorporationId = current.CorporationId;
            string? error = await PrepareHeaderAsync(model, await _workshops.CurrentIdAsync(user));
            if (error != null) return await FailRollbackAsync<Purchase>(error);

            current.SupplierId = model.SupplierId;
            current.SupplierName = model.SupplierName;
            current.ProductStorageId = model.ProductStorageId;
            current.InvoiceNumber = model.InvoiceNumber;
            current.PurchaseDate = model.PurchaseDate;
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(current);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Purchase>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            int corporationId = user.CorporationId!.Value;

            //Toma la compra antes de borrar: si alguien la esta cerrando, no se borra
            int claimed = await _context.Purchases
                .Where(item => item.PurchaseId == id && item.CorporationId == corporationId && item.Status == PurchaseStatus.Draft)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Status, PurchaseStatus.Cancelled));
            if (claimed == 0) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);

            await _context.PurchaseDetails.Where(item => item.PurchaseId == id).ExecuteDeleteAsync();
            await _context.Purchases.Where(item => item.PurchaseId == id).ExecuteDeleteAsync();
            await _transaction.CommitTransactionAsync();

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    //Valida y completa el encabezado; devuelve el mensaje si algo esta mal
    private async Task<string?> PrepareHeaderAsync(Purchase model, Guid? workshopId)
    {
        Supplier? supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.SupplierId == model.SupplierId && item.CorporationId == model.CorporationId);
        if (supplier == null) return _localizer[nameof(Resource.Inv_SelectSupplierError)];

        bool storageExists = await _context.ProductStorages.AnyAsync(item =>
            item.ProductStorageId == model.ProductStorageId &&
            item.CorporationId == model.CorporationId &&
            item.Active &&
            (workshopId == null || item.WorkshopId == workshopId));
        if (!storageExists) return _localizer[nameof(Resource.Inv_SelectStorageError)];

        model.SupplierName = supplier.Name;
        model.InvoiceNumber = string.IsNullOrWhiteSpace(model.InvoiceNumber) ? null : model.InvoiceNumber.Trim();
        model.PurchaseDate = model.PurchaseDate == default ? DateTime.Today : model.PurchaseDate.Date;

        if (model.InvoiceNumber == null) return null;

        bool invoiceRepeated = await _context.Purchases.AnyAsync(item =>
            item.CorporationId == model.CorporationId &&
            item.SupplierId == model.SupplierId &&
            item.InvoiceNumber == model.InvoiceNumber &&
            item.Status != PurchaseStatus.Cancelled &&
            item.PurchaseId != model.PurchaseId);

        return invoiceRepeated ? _localizer[nameof(Resource.Inv_InvoiceRepeated), model.InvoiceNumber].Value : null;
    }

    private Task<Purchase?> FindDraftAsync(Guid purchaseId, int corporationId)
    {
        return _context.Purchases.FirstOrDefaultAsync(item =>
            item.PurchaseId == purchaseId &&
            item.CorporationId == corporationId &&
            item.Status == PurchaseStatus.Draft);
    }

    public async Task<ActionResponse<PurchaseDetail>> AddDetailAsync(PurchaseDetail model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Generic_AuthIdFail)]);
            if (model.ProductId == Guid.Empty || model.Quantity <= 0 || model.UnitCost < 0)
                return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Inv_LineRequired)]);

            int corporationId = user.CorporationId!.Value;
            if (await FindDraftAsync(model.PurchaseId, corporationId) == null)
                return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);

            Product? product = await _context.Products
                .Include(item => item.Tax)
                .FirstOrDefaultAsync(item => item.ProductId == model.ProductId && item.CorporationId == corporationId);
            if (product == null) return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Inv_InvalidProduct)]);

            //El mismo producto no se repite: se suma la cantidad y queda el ultimo costo
            PurchaseDetail? current = await _context.PurchaseDetails
                .FirstOrDefaultAsync(item => item.PurchaseId == model.PurchaseId && item.ProductId == model.ProductId);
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
        if (user == null) return Fail<Purchase>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

        try
        {
            int corporationId = user.CorporationId!.Value;
            await _transaction.BeginTransactionAsync();
            Purchase? purchase = await _context.Purchases.Include(item => item.Details!).FirstOrDefaultAsync(item => item.PurchaseId == id && item.CorporationId == corporationId);
            if (purchase == null || purchase.Status != PurchaseStatus.Draft)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<Purchase>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);
            }

            if (purchase.Details == null || purchase.Details.Count == 0)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<Purchase>(_localizer[nameof(Resource.Inv_PurchaseNoItems)]);
            }

            //La compra se toma en una sola instruccion: si otro usuario la cerro primero, no entra dos veces
            int claimed = await _context.Purchases
                .Where(item => item.PurchaseId == purchase.PurchaseId && item.Status == PurchaseStatus.Draft)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Status, PurchaseStatus.Completed));
            if (claimed == 0)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<Purchase>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);
            }

            foreach (PurchaseDetail detail in purchase.Details)
            {
                Product? product = await _context.Products.FirstOrDefaultAsync(item => item.ProductId == detail.ProductId && item.CorporationId == corporationId);
                if (product == null)
                {
                    await _transaction.RollbackTransactionAsync();
                    return Fail<Purchase>(_localizer[nameof(Resource.Inv_InvalidProduct)]);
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
                    Reason = _localizer[nameof(Resource.Inv_PurchaseReason), purchase.PurchaseNumber], DateCreated = DateTime.UtcNow, UserId = user.Id,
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

    public async Task<ActionResponse<PurchaseDetail>> UpdateDetailAsync(PurchaseDetail model, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            if (model.Quantity <= 0 || model.UnitCost < 0) return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Inv_LineRequired)]);

            PurchaseDetail? current = await _context.PurchaseDetails
                .Include(item => item.Product!.Tax)
                .FirstOrDefaultAsync(item => item.PurchaseDetailId == model.PurchaseDetailId && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            if (await FindDraftAsync(current.PurchaseId, current.CorporationId) == null)
                return await FailRollbackAsync<PurchaseDetail>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);

            current.Quantity = model.Quantity;
            current.UnitCost = model.UnitCost;
            current.TaxRate = current.Product?.Tax?.Rate ?? 0;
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

    public async Task<ActionResponse<bool>> DeleteDetailAsync(Guid id, string username)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            PurchaseDetail? current = await _context.PurchaseDetails
                .FirstOrDefaultAsync(item => item.PurchaseDetailId == id && item.CorporationId == user.CorporationId);
            if (current == null) return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            if (await FindDraftAsync(current.PurchaseId, current.CorporationId) == null)
                return await FailRollbackAsync<bool>(_localizer[nameof(Resource.Inv_PurchaseNotDraft)]);

            _context.PurchaseDetails.Remove(current);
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

    private async Task<ActionResponse<T>> FailRollbackAsync<T>(string message)
    {
        await _transaction.RollbackTransactionAsync();
        return Fail<T>(message);
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
