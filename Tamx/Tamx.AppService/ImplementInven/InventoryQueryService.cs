using Tamx.AppInfra;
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

    public InventoryQueryService(DataContext context, IHttpContextAccessor httpContextAccessor, IUserHelper users, HttpErrorHandler errors)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
    }

    public async Task<ActionResponse<IEnumerable<ProductStock>>> GetStocksAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<ProductStock>>("No se pudo validar la corporacion del usuario.");

            var query = _context.ProductStocks.AsNoTracking()
                .Include(item => item.Product)
                .Include(item => item.ProductStorage)
                .Where(item => item.CorporationId == user.CorporationId);

            if (pagination.GuidId != Guid.Empty)
                query = query.Where(item => item.ProductId == pagination.GuidId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item => item.Product!.Name.Contains(filter) || item.ProductStorage!.StorageName.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<ProductStock> result = await query.OrderBy(item => item.Product!.Name).ThenBy(item => item.ProductStorage!.StorageName).Paginate(pagination).ToListAsync();
            return Success<IEnumerable<ProductStock>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<ProductStock>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<InventoryMovement>>> GetMovementsAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<InventoryMovement>>("No se pudo validar la corporacion del usuario.");

            var query = _context.InventoryMovements.AsNoTracking()
                .Include(item => item.Product)
                .Include(item => item.ProductStorage)
                .Include(item => item.WorkOrder)
                .Where(item => item.CorporationId == user.CorporationId);

            if (pagination.GuidId != Guid.Empty)
                query = query.Where(item => item.ProductId == pagination.GuidId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item => item.Product!.Name.Contains(filter) || item.ProductStorage!.StorageName.Contains(filter) || item.Reason.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            List<InventoryMovement> result = await query.OrderByDescending(item => item.DateCreated).Paginate(pagination).ToListAsync();
            return Success<IEnumerable<InventoryMovement>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<InventoryMovement>>(exception);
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
