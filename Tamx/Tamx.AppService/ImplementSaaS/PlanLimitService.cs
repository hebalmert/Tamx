using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementSaaS;

public class PlanLimitService : IPlanLimitService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public PlanLimitService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    //Solo cuentan los activos: desactivar libera cupo y conserva el historial
    public async Task<bool> VehiclesFullAsync(int corporationId)
    {
        SoftPlan? plan = await GetPlanAsync(corporationId);
        if (plan == null || plan.VehicleLimit == 0) return false;

        return await CountVehiclesAsync(corporationId) >= plan.VehicleLimit;
    }

    public async Task<bool> WorkshopsFullAsync(int corporationId)
    {
        SoftPlan? plan = await GetPlanAsync(corporationId);
        if (plan == null || plan.WorkshopLimit == 0) return false;

        return await CountWorkshopsAsync(corporationId) >= plan.WorkshopLimit;
    }

    public async Task<ActionResponse<PlanUsageDTO>> GetUsageAsync(string username)
    {
        try
        {
            User? user = await _users.GetUserByUserNameAsync(username);
            if (user?.CorporationId is not int corporationId) return Fail(nameof(Resource.Generic_AuthIdFail));

            Corporation? corporation = await _context.Corporations
                .AsNoTracking()
                .Include(x => x.SoftPlan)
                .FirstOrDefaultAsync(x => x.CorporationId == corporationId);
            if (corporation?.SoftPlan == null) return Fail(nameof(Resource.Generic_IdNotFound));

            PlatformSetting? setting = await _context.PlatformSettings.AsNoTracking().FirstOrDefaultAsync();

            return new ActionResponse<PlanUsageDTO>
            {
                WasSuccess = true,
                Result = new PlanUsageDTO
                {
                    CorporationName = corporation.Name!,
                    PlanName = corporation.SoftPlan.Name!,
                    Price = corporation.SoftPlan.Price,
                    DateEnd = corporation.DateEnd,
                    DaysLeft = Math.Max(0, (corporation.DateEnd.Date - DateTime.Today).Days),
                    Vehicles = await CountVehiclesAsync(corporationId),
                    VehicleLimit = corporation.SoftPlan.VehicleLimit,
                    Workshops = await CountWorkshopsAsync(corporationId),
                    WorkshopLimit = corporation.SoftPlan.WorkshopLimit,
                    SalesPhone = setting?.SalesPhone,
                    SalesEmail = setting?.SalesEmail
                }
            };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PlanUsageDTO>(exception);
        }
    }

    private async Task<SoftPlan?> GetPlanAsync(int corporationId)
        => await _context.Corporations
            .AsNoTracking()
            .Where(x => x.CorporationId == corporationId)
            .Select(x => x.SoftPlan)
            .FirstOrDefaultAsync();

    private async Task<int> CountVehiclesAsync(int corporationId)
        => await _context.Vehicles.CountAsync(x => x.CorporationId == corporationId && x.Active);

    private async Task<int> CountWorkshopsAsync(int corporationId)
        => await _context.Workshops.CountAsync(x => x.CorporationId == corporationId && x.Active);

    private ActionResponse<PlanUsageDTO> Fail(string resourceName)
        => new() { WasSuccess = false, Message = _localizer[resourceName] };
}
