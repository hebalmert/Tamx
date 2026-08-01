using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Mappings;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPersonas;

public class VehicleService : IVehicleService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMapperService _mapper;
    private readonly ITransactionManager _transaction;
    private readonly HttpErrorHandler _errors;
    private readonly IUserHelper _users;
    private readonly IStringLocalizer _localizer;

    public VehicleService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IMapperService mapper,
        ITransactionManager transaction,
        HttpErrorHandler errors,
        IUserHelper users,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _mapper = mapper;
        _transaction = transaction;
        _errors = errors;
        _users = users;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Vehicles
                .AsNoTracking()
                .Where(item => item.CorporationId == corporationId && item.Active);

            if (!string.IsNullOrWhiteSpace(filter))
            {
                string value = filter.Trim();
                query = query.Where(item =>
                    EF.Functions.Like(item.Plate, $"%{value}%")
                    || EF.Functions.Like(item.Brand, $"%{value}%")
                    || EF.Functions.Like(item.Model, $"%{value}%")
                    || (item.Vin != null && EF.Functions.Like(item.Vin, $"%{value}%")));
            }

            var result = await query
                .OrderBy(item => item.Plate)
                .Select(item => new GuidItemModel
                {
                    Value = item.VehicleId,
                    Name = item.Plate + " - " + item.Brand + " " + item.Model
                        + (item.Vin == null ? string.Empty : " | VIN: " + item.Vin)
                })
                .ToListAsync();

            result.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = "Seleccione un vehículo" });
            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<Vehicle>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<IEnumerable<Vehicle>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Vehicles
                .AsNoTracking()
                .Include(item => item.Client)
                .Where(item => item.CorporationId == corporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    EF.Functions.Like(item.Plate, $"%{filter}%")
                    || EF.Functions.Like(item.Brand, $"%{filter}%")
                    || EF.Functions.Like(item.Model, $"%{filter}%")
                    || (item.Vin != null && EF.Functions.Like(item.Vin, $"%{filter}%"))
                    || EF.Functions.Like(item.Client!.FirstName, $"%{filter}%")
                    || EF.Functions.Like(item.Client.LastName, $"%{filter}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var result = await query
                .OrderBy(item => item.Plate)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<Vehicle>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Vehicle>>(exception);
        }
    }

    public async Task<ActionResponse<Vehicle>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<Vehicle>(nameof(Resource.Generic_AuthIdFail));
            }

            var vehicle = await _context.Vehicles
                .AsNoTracking()
                .Include(item => item.Client)
                .FirstOrDefaultAsync(item =>
                    item.VehicleId == id
                    && item.CorporationId == corporationId);

            return vehicle == null
                ? Fail<Vehicle>(nameof(Resource.Generic_IdNotFound))
                : Success(vehicle);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Vehicle>(exception);
        }
    }

    public async Task<ActionResponse<Vehicle>> AddAsync(Vehicle model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user?.CorporationId is not int corporationId)
        {
            return Fail<Vehicle>(nameof(Resource.Generic_AuthIdFail));
        }

        if (!await ClientBelongsToCorporationAsync(model.ClientId, corporationId))
        {
            return Fail<Vehicle>(nameof(Resource.Generic_IdNotFound));
        }

        await _transaction.BeginTransactionAsync();

        try
        {
            model.VehicleId = Guid.Empty;
            model.Plate = model.Plate.Trim().ToUpperInvariant();
            NormalizeAndValidateVin(model);

            if (await VinExistsAsync(model.Vin, corporationId))
            {
                return FailMessage<Vehicle>("Ya existe un vehÃ­culo registrado con este VIN.");
            }

            model.CorporationId = corporationId;
            model.DateCreated = DateTime.Today;

            _context.Vehicles.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Vehicle>(exception);
        }
    }

    public async Task<ActionResponse<Vehicle>> UpdateAsync(Vehicle model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user?.CorporationId is not int corporationId)
        {
            return Fail<Vehicle>(nameof(Resource.Generic_AuthIdFail));
        }

        var current = await _context.Vehicles
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.VehicleId == model.VehicleId
                && item.CorporationId == corporationId);

        if (current == null || !await ClientBelongsToCorporationAsync(model.ClientId, corporationId))
        {
            return Fail<Vehicle>(nameof(Resource.Generic_IdNotFound));
        }

        await _transaction.BeginTransactionAsync();

        try
        {
            var updated = _mapper.Map<Vehicle, Vehicle>(model);
            updated.Plate = updated.Plate.Trim().ToUpperInvariant();
            NormalizeAndValidateVin(updated);

            if (await VinExistsAsync(updated.Vin, corporationId, updated.VehicleId))
            {
                return FailMessage<Vehicle>("Ya existe un vehÃ­culo registrado con este VIN.");
            }

            updated.CorporationId = corporationId;
            updated.DateCreated = current.DateCreated;

            _context.Vehicles.Update(updated);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(updated);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Vehicle>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user?.CorporationId is not int corporationId)
        {
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
        }

        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(item => item.VehicleId == id && item.CorporationId == corporationId);

        if (vehicle == null)
        {
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        }

        await _transaction.BeginTransactionAsync();

        try
        {
            _context.Vehicles.Remove(vehicle);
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

    private async Task<bool> ClientBelongsToCorporationAsync(Guid clientId, int corporationId)
    {
        return clientId != Guid.Empty
            && await _context.Clients.AnyAsync(item =>
                item.ClientId == clientId
                && item.CorporationId == corporationId);
    }

    private async Task<bool> VinExistsAsync(string? vin, int corporationId, Guid? excludedVehicleId = null)
    {
        if (string.IsNullOrWhiteSpace(vin))
        {
            return false;
        }

        return await _context.Vehicles.AnyAsync(item =>
            item.CorporationId == corporationId
            && item.Vin == vin
            && (!excludedVehicleId.HasValue || item.VehicleId != excludedVehicleId.Value));
    }

    private static void NormalizeAndValidateVin(Vehicle vehicle)
    {
        if (string.IsNullOrWhiteSpace(vehicle.Vin))
        {
            vehicle.Vin = null;
            return;
        }

        string normalizedVin = vehicle.Vin.Trim().Replace(" ", string.Empty).ToUpperInvariant();

        if (normalizedVin.Length != 17
            || normalizedVin.Any(character => !char.IsLetterOrDigit(character)
                || character is 'I' or 'O' or 'Q'))
        {
            throw new ApplicationException("El VIN debe contener 17 caracteres vÃ¡lidos.");
        }

        vehicle.Vin = normalizedVin;
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resourceName)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resourceName]
        };
    }

    private static ActionResponse<T> FailMessage<T>(string message)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = message
        };
    }

    private static ActionResponse<T> Success<T>(T result)
    {
        return new ActionResponse<T>
        {
            WasSuccess = true,
            Result = result
        };
    }
}
