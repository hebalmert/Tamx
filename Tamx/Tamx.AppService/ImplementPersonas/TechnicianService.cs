using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Mappings;
using Tamx.AppInfra.SecretProtection;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppInfra.UtilityTools;
using Tamx.AppService.InterfacePersonas;
using Tamx.AppService.ImplementEmails;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesEmails;
using Tamx.Domain.EntitiesPersonas;
using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.EntitiesEmailDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Tamx.xNotification.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementPersonas;

public class TechnicianService : ITechnicianService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMapperService _mapper;
    private readonly ITransactionManager _transaction;
    private readonly HttpErrorHandler _errors;
    private readonly IFileStorage _files;
    private readonly IUserHelper _users;
    private readonly IEmailDeliveryService _emailDelivery;
    private readonly ISecretProtector _protector;
    private readonly IUtilityTools _utility;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;

    public TechnicianService(DataContext context, IHttpContextAccessor httpContextAccessor, IMapperService mapper,
        ITransactionManager transaction, HttpErrorHandler errors, IFileStorage files, IUserHelper users,
        IEmailDeliveryService emailDelivery, ISecretProtector protector, IUtilityTools utility,
        IStringLocalizer localizer, IOptions<ImgSetting> images)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _mapper = mapper;
        _transaction = transaction;
        _errors = errors;
        _files = files;
        _users = users;
        _emailDelivery = emailDelivery;
        _protector = protector;
        _utility = utility;
        _localizer = localizer;
        _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            var result = await _context.Technicians.AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId && x.Active)
                .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
                .Select(x => new GuidItemModel { Value = x.TechnicianId, Name = x.FirstName + " " + x.LastName })
                .ToListAsync();
            result.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer[nameof(Resource.Select_Technician)] });
            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(ex);
        }
    }

    public async Task<ActionResponse<IEnumerable<Technician>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<IEnumerable<Technician>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.Technicians.AsNoTracking()
                .Include(x => x.TecPaymentConfig)
                .Where(x => x.CorporationId == user.CorporationId);
            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x => EF.Functions.Like(x.FirstName, $"%{filter}%") ||
                                         EF.Functions.Like(x.LastName, $"%{filter}%") ||
                                         EF.Functions.Like(x.FirstName + " " + x.LastName, $"%{filter}%") ||
                                         EF.Functions.Like(x.Email, $"%{filter}%"));
            }

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            var result = await query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName).Paginate(pagination).ToListAsync();
            var names = result.Select(x => x.UserName).ToList();
            var protegidos = await _context.Users
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId && x.UserName != null && names.Contains(x.UserName) && x.TwoFactorEnabled)
                .Select(x => x.UserName!)
                .ToListAsync();
            foreach (var item in result) item.TwoFactorEnabled = protegidos.Contains(item.UserName);
            await SetImageUrlsAsync(result);
            return Success<IEnumerable<Technician>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Technician>>(ex);
        }
    }

    public async Task<ActionResponse<Technician>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);
            if (user == null) return Fail<Technician>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Technicians.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TechnicianId == id && x.CorporationId == user.CorporationId);
            if (model == null) return Fail<Technician>(nameof(Resource.Generic_IdNotFound));
            model.ImageFullPath = await GetImageUrlAsync(model.Imagen);
            return Success(model);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<Technician>(ex);
        }
    }

    public async Task<ActionResponse<Technician>> AddAsync(Technician model, string username, string frontUrl)
    {
        if (!PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber))
            return new ActionResponse<Technician> { WasSuccess = false, Message = _localizer[nameof(Resource.Validation_PhoneParts)] };

        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Technician>(nameof(Resource.Generic_AuthIdFail));
        if (!await WorkshopIsValidAsync(model.WorkshopId, corporationId)) return Fail<Technician>(nameof(Resource.Workshop_Required));
        model.Workshop = null;
        var uniqueError = await ValidateUniqueAccountAsync(model.UserName, model.Email, null);
        if (uniqueError != null) return uniqueError;
        if (model.Active && !await HasEmailProviderAsync(owner.CorporationId!.Value))
            return Fail<Technician>(nameof(Resource.Generic_CorporationEmailProviderRequired));

        await _transaction.BeginTransactionAsync();
        try
        {
            model.TechnicianId = Guid.Empty;
            model.CorporationId = corporationId;
            model.DateCreated = DateTime.Today;
            model.UserType = UserType.Technician;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64))
                model.Imagen = await SaveImageAsync(model.ImgBase64, null);

            _context.Technicians.Add(model);
            await _transaction.SaveChangesAsync();

            if (model.Active)
            {
                var activation = await ActivateUserAsync(model, frontUrl);
                if (!activation.IsSuccess)
                {
                    await RemoveImageAsync(model.Imagen);
                    await _transaction.RollbackTransactionAsync();
                    return new ActionResponse<Technician> { WasSuccess = false, Message = activation.Message };
                }
            }

            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Technician>(ex);
        }
    }

    public async Task<ActionResponse<Technician>> UpdateAsync(Technician model, string frontUrl, string username)
    {
        if (!PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber))
            return new ActionResponse<Technician> { WasSuccess = false, Message = _localizer[nameof(Resource.Validation_PhoneParts)] };

        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Technician>(nameof(Resource.Generic_AuthIdFail));
        var current = await _context.Technicians.AsNoTracking()
            .FirstOrDefaultAsync(x => x.TechnicianId == model.TechnicianId && x.CorporationId == owner.CorporationId);
        if (current == null) return Fail<Technician>(nameof(Resource.Generic_IdNotFound));

        if (!await WorkshopIsValidAsync(model.WorkshopId, corporationId)) return Fail<Technician>(nameof(Resource.Workshop_Required));
        model.Workshop = null;
        model.UserName = current.UserName;
        var uniqueError = await ValidateUniqueAccountAsync(model.UserName, model.Email, model.TechnicianId);
        if (uniqueError != null) return uniqueError;
        if (model.Active && !await HasEmailProviderAsync(owner.CorporationId!.Value))
            return Fail<Technician>(nameof(Resource.Generic_CorporationEmailProviderRequired));

        await _transaction.BeginTransactionAsync();
        try
        {
            var updated = _mapper.Map<Technician, Technician>(model);
            updated.CorporationId = corporationId;
            updated.DateCreated = current.DateCreated;
            updated.UserType = UserType.Technician;
            updated.Imagen = current.Imagen;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64))
                updated.Imagen = await SaveImageAsync(model.ImgBase64, current.Imagen);

            _context.Technicians.Update(updated);
            await _transaction.SaveChangesAsync();

            var identity = await _users.GetUserByUserNameAsync(current.UserName);
            if (identity != null)
            {
                identity.FirstName = updated.FirstName;
                identity.LastName = updated.LastName;
                identity.Email = updated.Email;
                identity.PhoneNumber = updated.FullPhone;
                identity.PhotoUser = updated.Imagen;
                identity.JobPosition = "Technician";
                identity.Active = updated.Active;
                var updateResult = await _users.UpdateUserAsync(identity);
                if (!updateResult.Succeeded) throw new InvalidOperationException(_localizer[nameof(Resource.Generic_UserCreationFail)]);
            }
            else if (updated.Active)
            {
                var activation = await ActivateUserAsync(updated, frontUrl);
                if (!activation.IsSuccess) throw new InvalidOperationException(activation.Message);
            }

            await _transaction.CommitTransactionAsync();
            return Success(updated);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Technician>(ex);
        }
    }

    public async Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string frontUrl, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Technicians.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TechnicianId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            if (!model.Active) return new ActionResponse<bool> { WasSuccess = false, Message = "El técnico no está activo." };
            if (!await HasEmailProviderAsync(owner.CorporationId!.Value)) return Fail<bool>(nameof(Resource.Generic_CorporationEmailProviderRequired));

            var user = await _users.GetUserByUserNameAsync(model.UserName);
            if (user == null) return new ActionResponse<bool> { WasSuccess = false, Message = "No existe una cuenta para este técnico." };
            if (user.EmailConfirmed) return new ActionResponse<bool> { WasSuccess = false, Message = "La cuenta ya fue confirmada." };

            string password = _utility.GeneratePass(8);
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var reset = await _users.ResetPasswordAsync(user, token, password);
            if (!reset.Succeeded) return new ActionResponse<bool> { WasSuccess = false, Message = "No se pudo generar una clave temporal." };
            user.Pass = password;
            var response = await SendActivationEmailAsync(user, frontUrl);
            return new ActionResponse<bool> { WasSuccess = response.IsSuccess, Result = response.IsSuccess, Message = response.Message };
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<bool>(ex);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
        await _transaction.BeginTransactionAsync();
        try
        {
            var model = await _context.Technicians.FirstOrDefaultAsync(x => x.TechnicianId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            var identity = await _users.GetUserByUserNameAsync(model.UserName);
            if (identity != null)
            {
                var roles = await _context.UserRoleDetails.Where(x => x.UserId == identity.Id).ToListAsync();
                _context.UserRoleDetails.RemoveRange(roles);
                await _users.DeleteUser(model.UserName);
            }
            _context.Technicians.Remove(model);
            await _transaction.SaveChangesAsync();
            await RemoveImageAsync(model.Imagen);
            await _transaction.CommitTransactionAsync();
            return Success(true);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(ex);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private async Task<ActionResponse<Technician>?> ValidateUniqueAccountAsync(string username, string email, Guid? currentId)
    {
        if (await _users.GetUserByUserNameAsync(username) != null && currentId == null)
            return Fail<Technician>(nameof(Resource.Generic_UserNameAlreadyUsed));
        if (await _users.GetUserByEmailAsync(email) is User identity && (currentId == null || !string.Equals(identity.UserName, username, StringComparison.OrdinalIgnoreCase)))
            return Fail<Technician>(nameof(Resource.Generic_EmailAlreadyUsed));
        bool usernameExists = await _context.Usuarios.AnyAsync(x => x.UserName == username) ||
                              await _context.Managers.AnyAsync(x => x.UserName == username) ||
                              await _context.Clients.AnyAsync(x => x.UserName == username) ||
                              await _context.Technicians.AnyAsync(x => x.UserName == username && (!currentId.HasValue || x.TechnicianId != currentId));
        if (usernameExists) return Fail<Technician>(nameof(Resource.Generic_UserNameAlreadyUsed));
        bool emailExists = await _context.Usuarios.AnyAsync(x => x.Email == email) ||
                           await _context.Managers.AnyAsync(x => x.Email == email) ||
                           await _context.Clients.AnyAsync(x => x.Email == email) ||
                           await _context.Technicians.AnyAsync(x => x.Email == email && (!currentId.HasValue || x.TechnicianId != currentId));
        return emailExists ? Fail<Technician>(nameof(Resource.Generic_EmailAlreadyUsed)) : null;
    }

    private async Task<bool> HasEmailProviderAsync(int corporationId) => await _context.EmailProviderSettings.AsNoTracking()
        .AnyAsync(x => x.CorporationId == corporationId && x.Active && x.IsDefault);

    private async Task<Response> ActivateUserAsync(Technician model, string frontUrl)
    {
        var user = await _users.AddUserUsuarioAsync(model.FirstName, model.LastName, model.UserName, model.Email,
            model.FullPhone, model.Address, "Technician", model.CorporationId, model.Imagen ?? string.Empty,
            "Technician", model.Active, UserType.Technician);
        if (user == null) return new Response { IsSuccess = false, Message = _localizer[nameof(Resource.Generic_UserCreationFail)] };
        return await SendActivationEmailAsync(user, frontUrl);
    }

    private async Task<Response> SendActivationEmailAsync(User user, string frontUrl)
    {
        string token = await _users.GenerateEmailConfirmationTokenAsync(user);
        string link = $"{frontUrl}/api/accounts/ConfirmEmail?userid={user.Id}&token={token}";
        string subject = _localizer["AccountActivation_Subject"];
        string body = LocalizedEmailTemplateFactory.BuildAccountActivation(_localizer, user.FirstName, user.LastName, user.UserName, user.Pass, link);
        return await SendCorporateEmailAsync(user, subject, body);
    }

    private async Task<Response> SendCorporateEmailAsync(User user, string subject, string body)
    {
        var provider = await _context.EmailProviderSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CorporationId == user.CorporationId && x.Active && x.IsDefault);
        if (provider == null) return new Response { IsSuccess = false, Message = _localizer[nameof(Resource.Generic_CorporationEmailProviderRequired)] };
        var dto = new EmailDeliveryDTO
        {
            ProviderType = provider.ProviderType,
            SendGridApiKey = _protector.Unprotect(provider.SendGridApiKeyEncrypted),
            SmtpHost = provider.SmtpHost,
            SmtpPort = provider.SmtpPort ?? 0,
            SmtpUseSsl = provider.SmtpUseSsl,
            SmtpUser = provider.SmtpUser,
            SmtpPassword = _protector.Unprotect(provider.SmtpPasswordEncrypted),
            FromEmail = provider.FromEmail,
            FromName = provider.FromName,
            To = user.Email!,
            NameTo = $"{user.FirstName} {user.LastName}",
            Subject = subject,
            Body = body
        };
        return await _emailDelivery.SendAsync(dto);
    }

    private async Task<string> SaveImageAsync(string base64, string? currentName)
    {
        string name = currentName ?? $"{Guid.NewGuid()}.jpg";
        return await _files.SaveImageAsync(Convert.FromBase64String(base64), name, _images.ImgTechnicians);
    }
    private async Task RemoveImageAsync(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name)) await _files.RemoveFileAsync(_images.ImgTechnicians, name);
    }
    private async Task<string> GetImageUrlAsync(string? name) => string.IsNullOrWhiteSpace(name)
        ? _images.ImgNoImage
        : await _files.GetBlobSasUrlAsync(name, _images.ImgTechnicians, TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
    private async Task SetImageUrlsAsync(IEnumerable<Technician> models) => await Task.WhenAll(models.Select(async x => x.ImageFullPath = await GetImageUrlAsync(x.Imagen)));

    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };

    private Task<bool> WorkshopIsValidAsync(Guid? workshopId, int corporationId)
    {
        return _context.Workshops.AnyAsync(x => x.WorkshopId == workshopId && x.CorporationId == corporationId);
    }

}
