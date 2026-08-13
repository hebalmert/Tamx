using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesInven;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesInven;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementInven;

public class ProductStorageService : IProductStorageService
{
    private readonly DataContext _context; private readonly IHttpContextAccessor _http; private readonly ITransactionManager _transaction; private readonly IUserHelper _users; private readonly HttpErrorHandler _errors;
    public ProductStorageService(DataContext context, IHttpContextAccessor http, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors) { _context = context; _http = http; _transaction = transaction; _users = users; _errors = errors; }
    public async Task<ActionResponse<IEnumerable<ProductStorage>>> ComboAsync(string username) { User? user = await UserAsync(username); if (user == null) return Fail<IEnumerable<ProductStorage>>("Usuario sin corporacion."); return Success<IEnumerable<ProductStorage>>(await _context.ProductStorages.AsNoTracking().Where(x => x.CorporationId == user.CorporationId && x.Active).OrderBy(x => x.StorageName).ToListAsync()); }
    public async Task<ActionResponse<IEnumerable<ProductStorage>>> GetAsync(PaginationDTO pagination, string username) { try { User? user = await UserAsync(username); if (user == null) return Fail<IEnumerable<ProductStorage>>("Usuario sin corporacion."); var query = _context.ProductStorages.AsNoTracking().Where(x => x.CorporationId == user.CorporationId); if (!string.IsNullOrWhiteSpace(pagination.Filter)) query = query.Where(x => x.StorageName.Contains(pagination.Filter.Trim())); await _http.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber); return Success<IEnumerable<ProductStorage>>(await query.OrderBy(x => x.StorageName).Paginate(pagination).ToListAsync()); } catch (Exception ex) { return await _errors.HandleErrorAsync<IEnumerable<ProductStorage>>(ex); } }
    public async Task<ActionResponse<ProductStorage>> GetAsync(Guid id, string username)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return Fail<ProductStorage>("La bodega no es vÃ¡lida.");
            }

            User? user = await UserAsync(username);

            if (user == null)
            {
                return Fail<ProductStorage>("Usuario sin corporacion.");
            }

            ProductStorage? storage = await _context.ProductStorages
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.ProductStorageId == id
                    && item.CorporationId == user.CorporationId);

            return storage is null
                ? Fail<ProductStorage>("Bodega no encontrada.")
                : Success(storage);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<ProductStorage>(ex);
        }
    }
    public async Task<ActionResponse<ProductStorage>> AddAsync(ProductStorage model, string username) { User? user = await UserAsync(username); if (user == null || string.IsNullOrWhiteSpace(model.StorageName)) return Fail<ProductStorage>("El nombre de la bodega es obligatorio."); try { model.StorageName = model.StorageName.Trim(); model.CorporationId = user.CorporationId!.Value; await _transaction.BeginTransactionAsync(); _context.ProductStorages.Add(model); await _transaction.SaveChangesAsync(); await _transaction.CommitTransactionAsync(); return Success(model); } catch (Exception ex) { await _transaction.RollbackTransactionAsync(); return await _errors.HandleErrorAsync<ProductStorage>(ex); } }
    public async Task<ActionResponse<ProductStorage>> UpdateAsync(ProductStorage model, string username) { User? user = await UserAsync(username); if (user == null || string.IsNullOrWhiteSpace(model.StorageName)) return Fail<ProductStorage>("El nombre de la bodega es obligatorio."); var current = await _context.ProductStorages.FirstOrDefaultAsync(x => x.ProductStorageId == model.ProductStorageId && x.CorporationId == user.CorporationId); if (current == null) return Fail<ProductStorage>("Bodega no encontrada."); current.StorageName = model.StorageName.Trim(); current.Active = model.Active; try { await _transaction.SaveChangesAsync(); return Success(current); } catch (Exception ex) { return await _errors.HandleErrorAsync<ProductStorage>(ex); } }
    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username) { User? user = await UserAsync(username); if (user == null) return Fail<bool>("Usuario sin corporacion."); var current = await _context.ProductStorages.FirstOrDefaultAsync(x => x.ProductStorageId == id && x.CorporationId == user.CorporationId); if (current == null) return Fail<bool>("Bodega no encontrada."); bool inUse = await _context.ProductStocks.AnyAsync(x => x.ProductStorageId == id) || await _context.InventoryMovements.AnyAsync(x => x.ProductStorageId == id) || await _context.Purchases.AnyAsync(x => x.ProductStorageId == id); if (inUse) return Fail<bool>("No puede eliminar una bodega con inventario o movimientos. Desactívela."); try { _context.ProductStorages.Remove(current); await _transaction.SaveChangesAsync(); return Success(true); } catch (Exception ex) { return await _errors.HandleErrorAsync<bool>(ex); } }
    private async Task<User?> UserAsync(string username) { User? user = await _users.GetUserByUserNameAsync(username); return user?.CorporationId == null ? null : user; }
    private static ActionResponse<T> Success<T>(T value) => new() { WasSuccess = true, Result = value }; private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
