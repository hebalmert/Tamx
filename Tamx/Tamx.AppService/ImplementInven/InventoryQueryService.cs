using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.xFiles.SignatureHelper;
using Tamx.xFiles.FileHelper;
using Tamx.DomainLogic.SettingModels;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Microsoft.Extensions.Options;
using System.Globalization;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.xLanguage.Resources;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementInven;

public class InventoryQueryService : IInventoryQueryService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enums;
    private readonly IFileStorage _files;
    private readonly ImgSetting _images;
    private readonly IInventoryVoucherPdfService _pdf;

    private readonly IWorkshopContext _workshops;
    public InventoryQueryService(DataContext context, IHttpContextAccessor httpContextAccessor, IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer, IEnumMultilLanguageService enums, IFileStorage files, IOptions<ImgSetting> images, IInventoryVoucherPdfService pdf, IWorkshopContext workshops)
    {
        _workshops = workshops;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _enums = enums;
        _files = files;
        _images = images.Value;
        _pdf = pdf;
    }

    public async Task<ActionResponse<IEnumerable<ProductStockDTO>>> GetStocksAsync(InventoryFilterDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<ProductStockDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var query = _context.ProductStocks
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            //Sin bodega escogida se lista lo del taller actual; al consultar una bodega se muestra lo que tiene
            bool hasStorage = pagination.ProductStorageId is { } selected && selected != Guid.Empty;
            Guid? workshopId = hasStorage ? null : await _workshops.CurrentIdAsync(user);
            if (workshopId != null) query = query.Where(item => item.ProductStorage!.WorkshopId == workshopId);

            if (pagination.GuidId is { } productId && productId != Guid.Empty)
                query = query.Where(item => item.ProductId == productId);

            if (pagination.ProductStorageId is { } storageId && storageId != Guid.Empty)
                query = query.Where(item => item.ProductStorageId == storageId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item => item.Product!.Name.Contains(filter) || item.ProductStorage!.StorageName.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<ProductStockDTO> result = await query
                .OrderBy(item => item.Product!.Name)
                .ThenBy(item => item.ProductStorage!.StorageName)
                .Paginate(pagination)
                .Select(item => new ProductStockDTO
                {
                    ProductId = item.ProductId,
                    ProductCategoryId = item.Product!.ProductCategoryId,
                    ProductName = item.Product.Name,
                    ProductStorageId = item.ProductStorageId,
                    StorageName = item.ProductStorage!.StorageName,
                    Stock = item.Stock
                })
                .ToListAsync();

            return Success<IEnumerable<ProductStockDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductStockDTO>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<InventoryMovementDTO>>> GetMovementsAsync(InventoryFilterDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<InventoryMovementDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var query = InWorkshop(FilterMovements(pagination, user.CorporationId!.Value), await _workshops.CurrentIdAsync(user));

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<InventoryMovementDTO> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .Select(item => new InventoryMovementDTO
                {
                    DateCreated = item.DateCreated,
                    MovementType = item.MovementType,
                    ProductName = item.Product!.Name,
                    StorageName = item.ProductStorage!.StorageName,
                    StockBefore = item.StockBefore,
                    StockAfter = item.StockAfter,
                    UserByName = item.UserByName,
                    Reason = item.Reason,
                    InventoryMovementId = item.InventoryMovementId,
                    DocumentNumber = item.DocumentNumber,
                    ResponsibleName = item.ResponsibleName
                })
                .ToListAsync();

            return Success<IEnumerable<InventoryMovementDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<InventoryMovementDTO>>(exception);
        }
    }

    public async Task<ActionResponse<InventorySummaryDTO>> GetSummaryAsync(InventoryFilterDTO filter, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<InventorySummaryDTO>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Guid productId = filter.GuidId ?? Guid.Empty;

            var stocks = _context.ProductStocks
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.ProductId == productId);

            Guid? workshopId = await _workshops.CurrentIdAsync(user);
            if (workshopId != null) stocks = stocks.Where(item => item.ProductStorage!.WorkshopId == workshopId);

            if (filter.ProductStorageId is { } storageId && storageId != Guid.Empty)
                stocks = stocks.Where(item => item.ProductStorageId == storageId);

            var movements = InWorkshop(FilterMovements(filter, user.CorporationId!.Value), workshopId);

            InventorySummaryDTO summary = new()
            {
                ProductName = await _context.Products
                    .Where(item => item.ProductId == productId && item.CorporationId == user.CorporationId)
                    .Select(item => item.Name)
                    .FirstOrDefaultAsync(),
                CurrentStock = await stocks.SumAsync(item => item.Stock),
                Entries = await movements
                    .Where(item => item.StockAfter > item.StockBefore)
                    .SumAsync(item => item.StockAfter - item.StockBefore),
                Exits = await movements
                    .Where(item => item.StockAfter < item.StockBefore)
                    .SumAsync(item => item.StockBefore - item.StockAfter)
            };

            return Success(summary);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<InventorySummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Guid? workshopId = await _workshops.CurrentIdAsync(user);

            //Incluye las inactivas porque pueden tener existencias e historia
            List<GuidItemModel> list = await _context.ProductStorages
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && (workshopId == null || item.WorkshopId == workshopId))
                .OrderBy(item => item.StorageName)
                .Select(item => new GuidItemModel { Value = item.ProductStorageId, Name = item.StorageName })
                .ToListAsync();

            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_AllStorages)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    //Bodegas de las que se puede dar de baja: las activas del taller sobre el que se trabaja
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> RemovalStoragesComboAsync(string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Guid? workshopId = await _workshops.CurrentIdAsync(user);

            List<GuidItemModel> list = await _context.ProductStorages
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.Active)
                .Where(item => workshopId == null || item.WorkshopId == workshopId)
                .OrderBy(item => item.StorageName)
                .Select(item => new GuidItemModel { Value = item.ProductStorageId, Name = item.StorageName })
                .ToListAsync();

            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Storage)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    //Destinos de un traslado: bodegas activas distintas de la de origen
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> TargetStoragesComboAsync(Guid sourceId, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            //Sin origen es la lista de "Sale de": solo las bodegas de las que el usuario puede sacar
            Guid? limitId = sourceId == Guid.Empty ? await _workshops.LimitIdAsync(user) : null;

            List<GuidItemModel> list = await _context.ProductStorages
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.Active && item.ProductStorageId != sourceId)
                .Where(item => limitId == null || item.WorkshopId == limitId)
                .OrderBy(item => item.Workshop!.Name)
                .ThenBy(item => item.StorageName)
                .Select(item => new GuidItemModel
                {
                    Value = item.ProductStorageId,
                    Name = item.Workshop == null ? item.StorageName : item.StorageName + " (" + item.Workshop.Name + ")"
                })
                .ToListAsync();

            list.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Storage)] });

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    //Comprobante de un traslado o de una baja. offsetMinutes es la diferencia del navegador con UTC
    public async Task<ActionResponse<byte[]>> GetVoucherAsync(Guid movementId, int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            var movement = await _context.InventoryMovements
                .AsNoTracking()
                .Where(item => item.InventoryMovementId == movementId && item.CorporationId == user.CorporationId && item.DocumentNumber != null)
                .Select(item => new
                {
                    item.MovementType,
                    item.ProductId,
                    item.DocumentNumber,
                    item.DateCreated,
                    item.Quantity,
                    item.Reason,
                    item.ResponsibleName,
                    item.UserByName,
                    StorageName = item.ProductStorage!.StorageName,
                    ProductName = item.Product!.Name,
                    CategoryName = item.Product!.ProductCategory!.Name
                })
                .FirstOrDefaultAsync();

            if (movement == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            bool isTransfer = movement.MovementType != InventoryMovementType.ManualAdjustment;
            string? fromStorage = movement.StorageName;
            string? toStorage = null;

            //El traslado son dos movimientos con el mismo numero: salida y entrada
            if (isTransfer)
            {
                var legs = await _context.InventoryMovements
                    .AsNoTracking()
                    .Where(item => item.CorporationId == user.CorporationId && item.DocumentNumber == movement.DocumentNumber
                        && (item.MovementType == InventoryMovementType.TransferOut || item.MovementType == InventoryMovementType.TransferIn))
                    .Select(item => new { item.MovementType, item.ProductStorage!.StorageName })
                    .ToListAsync();

                fromStorage = legs.FirstOrDefault(item => item.MovementType == InventoryMovementType.TransferOut)?.StorageName;
                toStorage = legs.FirstOrDefault(item => item.MovementType == InventoryMovementType.TransferIn)?.StorageName;
            }

            var corporation = await _context.Corporations
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId);

            var model = new InventoryVoucherPdfDTO
            {
                CorporationName = corporation?.Name ?? string.Empty,
                CorporationDocument = corporation?.NroDocument,
                CorporationAddress = corporation?.Address,
                CorporationPhone = string.Join(" - ", new[] { corporation?.Phone, corporation?.Phone2 }.Where(phone => !string.IsNullOrWhiteSpace(phone))),
                Logo = await GetLogoAsync(corporation?.Imagen),
                IsTransfer = isTransfer,
                Number = $"{(isTransfer ? "TR" : "BJ")}-{movement.DocumentNumber:0000}",
                Date = movement.DateCreated.AddMinutes(offsetMinutes),
                FromStorage = fromStorage,
                ToStorage = toStorage,
                Responsible = movement.ResponsibleName,
                RecordedBy = movement.UserByName,
                Product = movement.ProductName,
                Category = movement.CategoryName,
                Quantity = Math.Abs(movement.Quantity),
                Reason = movement.Reason
            };

            return Success(_pdf.Create(model));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<byte[]>(exception);
        }
    }

    //Si el logo no se puede leer, el comprobante sale sin el
    private async Task<byte[]?> GetLogoAsync(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        try
        {
            var file = await _files.GetFileBase64Async(fileName, _images.ImgCorporation);
            string? data = file?.Base64;

            return data == null ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetTransfersAsync(InventoryFilterDTO pagination, string username)
    {
        //El traslado se lista por su salida; la entrada solo aporta la bodega destino
        return GetDocumentsAsync(pagination, InventoryMovementType.TransferOut, username);
    }

    public Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetRemovalsAsync(InventoryFilterDTO pagination, string username)
    {
        return GetDocumentsAsync(pagination, InventoryMovementType.ManualAdjustment, username);
    }

    //Productos con existencia en una bodega, para escoger que trasladar o descargar
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> StockProductsComboAsync(Guid storageId, string? filter, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            string text = filter?.Trim() ?? string.Empty;

            List<GuidItemModel> list = await _context.ProductStocks
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && item.ProductStorageId == storageId
                    && item.Stock > 0 && item.Product!.Active && item.Product.Name.Contains(text))
                .OrderBy(item => item.Product!.Name)
                .Take(20)
                .Select(item => new GuidItemModel { Value = item.ProductId, Name = item.Product!.Name })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(list);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    private async Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetDocumentsAsync(InventoryFilterDTO pagination, InventoryMovementType type, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<InventoryDocumentDTO>>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            pagination.MovementType = (int)type;
            var query = FilterMovements(pagination, user.CorporationId!.Value)
                .Where(item => item.DocumentNumber != null);

            //Un traslado se ve tanto en el taller que envia como en el que recibe
            Guid? workshopId = await _workshops.CurrentIdAsync(user);
            if (workshopId != null)
            {
                query = type == InventoryMovementType.TransferOut
                    ? query.Where(item => item.ProductStorage!.WorkshopId == workshopId
                        || _context.InventoryMovements.Any(leg => leg.CorporationId == item.CorporationId
                            && leg.DocumentNumber == item.DocumentNumber
                            && leg.MovementType == InventoryMovementType.TransferIn
                            && leg.ProductStorage!.WorkshopId == workshopId))
                    : InWorkshop(query, workshopId);
            }

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string text = pagination.Filter.Trim();
                int number = ParseDocumentNumber(text);
                query = query.Where(item => item.DocumentNumber == number
                    || item.Product!.Name.Contains(text)
                    || item.ResponsibleName!.Contains(text));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<InventoryDocumentDTO> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .Select(item => new InventoryDocumentDTO
                {
                    InventoryMovementId = item.InventoryMovementId,
                    IsTransfer = item.MovementType == InventoryMovementType.TransferOut,
                    DocumentNumber = item.DocumentNumber!.Value,
                    DateCreated = item.DateCreated,
                    ProductName = item.Product!.Name,
                    CategoryName = item.Product!.ProductCategory!.Name,
                    StorageName = item.ProductStorage!.StorageName,
                    ToStorageName = item.MovementType == InventoryMovementType.TransferOut
                        ? _context.InventoryMovements
                            .Where(leg => leg.CorporationId == item.CorporationId
                                && leg.DocumentNumber == item.DocumentNumber
                                && leg.MovementType == InventoryMovementType.TransferIn)
                            .Select(leg => leg.ProductStorage!.StorageName)
                            .FirstOrDefault()
                        : null,
                    Quantity = -item.Quantity,
                    ResponsibleName = item.ResponsibleName,
                    UserByName = item.UserByName,
                    Reason = item.Reason
                })
                .ToListAsync();

            return Success<IEnumerable<InventoryDocumentDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<InventoryDocumentDTO>>(exception);
        }
    }

    //Acepta el numero solo o con prefijo: 1, 0001, TR-0001
    private static int ParseDocumentNumber(string text)
    {
        string digits = text[(text.IndexOf('-') + 1)..];

        return int.TryParse(digits, out int number) ? number : -1;
    }

    public ActionResponse<IEnumerable<IntItemModel>> MovementTypesCombo()
    {
        return Success<IEnumerable<IntItemModel>>(
            _enums.GetEnumSelectList<InventoryMovementType>(nameof(Resource.Select_AllTypes)));
    }

    private static IQueryable<InventoryMovement> InWorkshop(IQueryable<InventoryMovement> query, Guid? workshopId)
    {
        return workshopId == null
            ? query
            : query.Where(item => item.ProductStorage!.WorkshopId == workshopId);
    }

    //Los mismos filtros para la lista y para los totales
    private IQueryable<InventoryMovement> FilterMovements(InventoryFilterDTO filter, int corporationId)
    {
        var query = _context.InventoryMovements
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId);

        if (filter.GuidId is { } productId && productId != Guid.Empty)
            query = query.Where(item => item.ProductId == productId);

        if (filter.ProductStorageId is { } storageId && storageId != Guid.Empty)
            query = query.Where(item => item.ProductStorageId == storageId);

        if (filter.MovementType != 0)
        {
            var type = (InventoryMovementType)filter.MovementType;
            query = query.Where(item => item.MovementType == type);
        }

        //Las fechas llegan en UTC desde el navegador; el final no se incluye
        if (DateTime.TryParse(filter.DateStart, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime start))
            query = query.Where(item => item.DateCreated >= start);

        if (DateTime.TryParse(filter.DateEnd, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime end))
            query = query.Where(item => item.DateCreated < end);

        return query;
    }

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
