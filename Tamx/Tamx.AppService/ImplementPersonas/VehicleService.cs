using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Mappings;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.AppService.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EntitiesSoftDTO;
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
    private readonly IPlanLimitService _limits;
    private readonly IStringLocalizer _localizer;

    public VehicleService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IMapperService mapper,
        ITransactionManager transaction,
        HttpErrorHandler errors,
        IUserHelper users,
        IPlanLimitService limits,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _mapper = mapper;
        _transaction = transaction;
        _errors = errors;
        _users = users;
        _limits = limits;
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

    public async Task<ActionResponse<IEnumerable<VehicleListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<IEnumerable<VehicleListDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Vehicles
                .AsNoTracking()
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
                    || EF.Functions.Like(item.Client.LastName, $"%{filter}%")
                    || (item.Client.BusinessName != null && EF.Functions.Like(item.Client.BusinessName, $"%{filter}%")));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var result = await query
                .OrderBy(item => item.Plate)
                .Paginate(pagination)
                .Select(item => new VehicleListDTO
                {
                    VehicleId = item.VehicleId,
                    Plate = item.Plate,
                    Brand = item.Brand,
                    Model = item.Model,
                    Year = item.Year,
                    VehicleType = item.VehicleType,
                    Color = item.Color,
                    ClientName = string.IsNullOrEmpty(item.Client!.BusinessName)
                        ? item.Client.FirstName + " " + item.Client.LastName
                        : item.Client.BusinessName,
                    Mileage = item.Mileage,
                    Active = item.Active
                })
                .ToListAsync();

            return Success<IEnumerable<VehicleListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<VehicleListDTO>>(exception);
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
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<Vehicle>(nameof(Resource.Generic_AuthIdFail));
            }

            model.VehicleId = Guid.Empty;

            var error = await ValidateAsync(model, corporationId);
            if (error != null) return error;

            if (model.Active && await _limits.VehiclesFullAsync(corporationId))
            {
                return Fail<Vehicle>(nameof(Resource.Plan_VehicleLimitReached));
            }

            model.CorporationId = corporationId;
            model.DateCreated = DateTime.Today;

            await _transaction.BeginTransactionAsync();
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
        try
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

            if (current == null) return Fail<Vehicle>(nameof(Resource.Generic_IdNotFound));

            var updated = _mapper.Map<Vehicle, Vehicle>(model);

            var error = await ValidateAsync(updated, corporationId);
            if (error != null) return error;

            //Reactivar tambien ocupa cupo
            if (updated.Active && !current.Active && await _limits.VehiclesFullAsync(corporationId))
            {
                return Fail<Vehicle>(nameof(Resource.Plan_VehicleLimitReached));
            }

            updated.CorporationId = corporationId;
            updated.DateCreated = current.DateCreated;

            await _transaction.BeginTransactionAsync();

            //Las ordenes anteriores que aun no tienen placa se quedan con la que habia
            if (current.Plate != updated.Plate)
            {
                var orders = await _context.WorkOrders
                    .Where(order => order.VehicleId == current.VehicleId
                        && order.CorporationId == corporationId
                        && order.VehiclePlate == null)
                    .ToListAsync();

                orders.ForEach(order => order.VehiclePlate = current.Plate);
            }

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

    //Solo informa: la misma placa puede estar en dos carros (otro estado o placa trasladada)
    public async Task<ActionResponse<PlateCheckDTO>> CheckPlateAsync(string plate, Guid? vehicleId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<PlateCheckDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            string value = (plate ?? string.Empty).Trim().ToUpperInvariant();

            string? other = await _context.Vehicles
                .AsNoTracking()
                .Where(item => item.CorporationId == corporationId
                    && item.Active
                    && item.Plate == value
                    && item.VehicleId != vehicleId)
                .Select(item => item.Brand + " " + item.Model + " - " + item.Client!.FirstName + " " + item.Client.LastName)
                .FirstOrDefaultAsync();

            return Success(new PlateCheckDTO { VehicleName = other });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PlateCheckDTO>(exception);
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

    //Deja la placa y el VIN normalizados y devuelve el primer incumplimiento, o null
    private async Task<ActionResponse<Vehicle>?> ValidateAsync(Vehicle model, int corporationId)
    {
        //Solo se guarda el ClientId: si viajara el objeto, EF lo grabaria y pisaria el cambio de dueno
        model.Client = null;
        model.Corporation = null;

        if (!await ClientBelongsToCorporationAsync(model.ClientId, corporationId))
        {
            return Fail<Vehicle>(nameof(Resource.Vehicle_SelectClient));
        }

        model.Plate = model.Plate.Trim().ToUpperInvariant();
        model.Vin = string.IsNullOrWhiteSpace(model.Vin)
            ? null
            : model.Vin.Trim().Replace(" ", string.Empty).ToUpperInvariant();

        if (model.Vin != null && (model.Vin.Length != 17
            || model.Vin.Any(character => !char.IsLetterOrDigit(character) || character is 'I' or 'O' or 'Q')))
        {
            return Fail<Vehicle>(nameof(Resource.Vehicle_VinInvalid));
        }

        Guid? excluded = model.VehicleId == Guid.Empty ? null : model.VehicleId;

        return await VinExistsAsync(model.Vin, corporationId, excluded)
            ? Fail<Vehicle>(nameof(Resource.Vehicle_VinExists))
            : null;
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

    private static ActionResponse<T> Success<T>(T result)
    {
        return new ActionResponse<T>
        {
            WasSuccess = true,
            Result = result
        };
    }
}
