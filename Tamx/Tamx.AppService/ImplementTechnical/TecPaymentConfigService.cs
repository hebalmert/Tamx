using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfaceTechnical;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementTechnical;

public class TecPaymentConfigService : ITecPaymentConfigService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public TecPaymentConfigService(DataContext context, IUserHelper users, HttpErrorHandler errors, IStringLocalizer localizer)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<TecPaymentConfig>> GetByTechnicianAsync(Guid technicianId, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<TecPaymentConfig>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.TecPaymentConfigs.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TechnicianId == technicianId && x.CorporationId == owner.CorporationId);

            // El repositorio HTTP genérico deserializa las respuestas exitosas.
            // Retornamos un modelo transitorio para el primer registro, en vez de un 204 sin contenido.
            return Success(model ?? new TecPaymentConfig { TechnicianId = technicianId });
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<TecPaymentConfig>(ex);
        }
    }

    public async Task<ActionResponse<TecPaymentConfig>> AddAsync(TecPaymentConfig model, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<TecPaymentConfig>(nameof(Resource.Generic_AuthIdFail));
        if (!await TechnicianExistsAsync(model.TechnicianId, corporationId)) return Fail<TecPaymentConfig>(nameof(Resource.Generic_IdNotFound));
        if (await _context.TecPaymentConfigs.AnyAsync(x => x.TechnicianId == model.TechnicianId)) return Fail<TecPaymentConfig>("TecPaymentConfig_AlreadyExists");

        try
        {
            ApplyAudit(model, owner, corporationId, isNew: true);
            _context.TecPaymentConfigs.Add(model);
            await _context.SaveChangesAsync();
            return Success(model);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<TecPaymentConfig>(ex);
        }
    }

    public async Task<ActionResponse<TecPaymentConfig>> UpdateAsync(TecPaymentConfig model, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<TecPaymentConfig>(nameof(Resource.Generic_AuthIdFail));
        var current = await _context.TecPaymentConfigs.FirstOrDefaultAsync(x => x.TecPaymentConfigId == model.TecPaymentConfigId && x.CorporationId == corporationId);
        if (current == null) return Fail<TecPaymentConfig>(nameof(Resource.Generic_IdNotFound));

        try
        {
            current.PaymentMethod = model.PaymentMethod;
            current.PaymentValue = model.PaymentValue;
            current.Active = model.Active;
            current.LastModifiedDate = DateTime.UtcNow;
            current.LastModifiedByUserId = owner.Id;
            current.LastModifiedByName = GetFullName(owner);
            await _context.SaveChangesAsync();
            return Success(current);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<TecPaymentConfig>(ex);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private Task<bool> TechnicianExistsAsync(Guid technicianId, int corporationId)
        => _context.Technicians.AnyAsync(x => x.TechnicianId == technicianId && x.CorporationId == corporationId);

    private static void ApplyAudit(TecPaymentConfig model, User owner, int corporationId, bool isNew)
    {
        DateTime now = DateTime.UtcNow;
        model.TecPaymentConfigId = Guid.Empty;
        model.CorporationId = corporationId;
        model.CreatedDate = isNew ? now : model.CreatedDate;
        model.LastModifiedDate = now;
        model.LastModifiedByUserId = owner.Id;
        model.LastModifiedByName = GetFullName(owner);
    }

    private static string GetFullName(User user) => $"{user.FirstName} {user.LastName}".Trim();
    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
