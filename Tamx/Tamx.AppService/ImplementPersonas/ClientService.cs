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
using Tamx.Domain.EntitiesPersonas;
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

public class ClientService : IClientService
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

    public ClientService(DataContext context, IHttpContextAccessor httpContextAccessor, IMapperService mapper,
        ITransactionManager transaction, HttpErrorHandler errors, IFileStorage files, IUserHelper users,
        IEmailDeliveryService emailDelivery, ISecretProtector protector, IUtilityTools utility,
        IStringLocalizer localizer, IOptions<ImgSetting> images)
    {
        _context = context; _httpContextAccessor = httpContextAccessor; _mapper = mapper;
        _transaction = transaction; _errors = errors; _files = files; _users = users;
        _emailDelivery = emailDelivery; _protector = protector; _utility = utility;
        _localizer = localizer; _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            var query = _context.Clients.AsNoTracking().Where(x => x.CorporationId == owner.CorporationId && x.Active);
            if (!string.IsNullOrWhiteSpace(filter))
                query = query.Where(x => EF.Functions.Like(x.BusinessName ?? "", $"%{filter}%") || EF.Functions.Like(x.FirstName + " " + x.LastName, $"%{filter}%"));
            var result = await query.OrderBy(x => x.BusinessName).ThenBy(x => x.FirstName)
                .Select(x => new GuidItemModel { Value = x.ClientId, Name = string.IsNullOrWhiteSpace(x.BusinessName) ? x.FirstName + " " + x.LastName : x.BusinessName })
                .ToListAsync();
            // El placeholder solo aplica al <select> completo; en busquedas (autocomplete) no se agrega.
            if (string.IsNullOrWhiteSpace(filter))
                result.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = "[Seleccione Cliente]" });
            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(ex);
        }
    }

    public async Task<ActionResponse<IEnumerable<Client>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<IEnumerable<Client>>(nameof(Resource.Generic_AuthIdFail));
            var query = _context.Clients.AsNoTracking().Where(x => x.CorporationId == owner.CorporationId);
            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x => EF.Functions.Like(x.BusinessName ?? "", $"%{filter}%") ||
                                         EF.Functions.Like(x.FirstName, $"%{filter}%") ||
                                         EF.Functions.Like(x.LastName, $"%{filter}%") ||
                                         EF.Functions.Like(x.Email, $"%{filter}%"));
            }
            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            var result = await query.OrderBy(x => x.BusinessName).ThenBy(x => x.FirstName).Paginate(pagination).ToListAsync();
            var names = result.Select(x => x.UserName).ToList();
            var protegidos = await _context.Users
                .AsNoTracking()
                .Where(x => x.CorporationId == owner.CorporationId && x.UserName != null && names.Contains(x.UserName) && x.TwoFactorEnabled)
                .Select(x => x.UserName!)
                .ToListAsync();
            foreach (var item in result) item.TwoFactorEnabled = protegidos.Contains(item.UserName);
            await Task.WhenAll(result.Select(async x => x.ImageFullPath = await GetImageUrlAsync(x.Imagen)));
            return Success<IEnumerable<Client>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Client>>(ex);
        }
    }

    public async Task<ActionResponse<Client>> GetAsync(Guid id, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<Client>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(x => x.ClientId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<Client>(nameof(Resource.Generic_IdNotFound));
            model.ImageFullPath = await GetImageUrlAsync(model.Imagen);
            return Success(model);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<Client>(ex);
        }
    }

    public async Task<ActionResponse<Client>> AddAsync(Client model, string username, string frontUrl)
    {
        if (!PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber))
            return new ActionResponse<Client> { WasSuccess = false, Message = _localizer[nameof(Resource.Validation_PhoneParts)] };

        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Client>(nameof(Resource.Generic_AuthIdFail));
        if (!await IsValidDocumentTypeAsync(model.DocumentTypeId, corporationId))
            return new ActionResponse<Client> { WasSuccess = false, Message = "Debe seleccionar un tipo de documento válido." };
        var uniqueError = await ValidateUniqueAccountAsync(model.UserName, model.Email, null);
        if (uniqueError != null) return uniqueError;
        if (model.CreateAccount && !await HasEmailProviderAsync(owner.CorporationId!.Value))
            return Fail<Client>(nameof(Resource.Generic_CorporationEmailProviderRequired));

        await _transaction.BeginTransactionAsync();
        try
        {
            if (!model.Active) model.CreateAccount = false;
            model.ClientId = Guid.Empty;
            model.CorporationId = corporationId;
            model.DateCreated = DateTime.Today;
            model.UserType = UserType.Client;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64)) model.Imagen = await SaveImageAsync(model.ImgBase64, null);
            _context.Clients.Add(model);
            await _transaction.SaveChangesAsync();

            if (model.CreateAccount)
            {
                var activation = await ActivateUserAsync(model, frontUrl);
                if (!activation.IsSuccess)
                {
                    await RemoveImageAsync(model.Imagen);
                    await _transaction.RollbackTransactionAsync();
                    return new ActionResponse<Client> { WasSuccess = false, Message = activation.Message };
                }
            }
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Client>(ex);
        }
    }

    public async Task<ActionResponse<Client>> UpdateAsync(Client model, string frontUrl, string username)
    {
        if (!PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber))
            return new ActionResponse<Client> { WasSuccess = false, Message = _localizer[nameof(Resource.Validation_PhoneParts)] };

        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Client>(nameof(Resource.Generic_AuthIdFail));
        if (!await IsValidDocumentTypeAsync(model.DocumentTypeId, corporationId))
            return new ActionResponse<Client> { WasSuccess = false, Message = "Debe seleccionar un tipo de documento válido." };
        var current = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(x => x.ClientId == model.ClientId && x.CorporationId == owner.CorporationId);
        if (current == null) return Fail<Client>(nameof(Resource.Generic_IdNotFound));
        model.UserName = current.UserName;
        if (!model.Active) model.CreateAccount = false;
        var uniqueError = await ValidateUniqueAccountAsync(model.UserName, model.Email, model.ClientId);
        if (uniqueError != null) return uniqueError;
        if (model.CreateAccount && !await HasEmailProviderAsync(owner.CorporationId!.Value))
            return Fail<Client>(nameof(Resource.Generic_CorporationEmailProviderRequired));

        await _transaction.BeginTransactionAsync();
        try
        {
            var updated = _mapper.Map<Client, Client>(model);
            updated.CorporationId = corporationId;
            updated.DateCreated = current.DateCreated;
            updated.UserType = UserType.Client;
            updated.Imagen = current.Imagen;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64)) updated.Imagen = await SaveImageAsync(model.ImgBase64, current.Imagen);
            _context.Clients.Update(updated);
            await _transaction.SaveChangesAsync();

            var identity = await _users.GetUserByUserNameAsync(current.UserName);
            if (identity != null && !updated.CreateAccount)
            {
                var roles = await _context.UserRoleDetails.Where(x => x.UserId == identity.Id).ToListAsync();
                _context.UserRoleDetails.RemoveRange(roles);
                await _users.DeleteUser(current.UserName);
            }
            else if (identity != null)
            {
                identity.FirstName = updated.FirstName; identity.LastName = updated.LastName;
                identity.Email = updated.Email; identity.PhoneNumber = updated.FullPhone;
                identity.PhotoUser = updated.Imagen; identity.JobPosition = "Client"; identity.Active = updated.Active;
                var result = await _users.UpdateUserAsync(identity);
                if (!result.Succeeded) throw new InvalidOperationException(_localizer[nameof(Resource.Generic_UserCreationFail)]);
            }
            else if (updated.CreateAccount)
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
            return await _errors.HandleErrorAsync<Client>(ex);
        }
    }

    public async Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string frontUrl, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(x => x.ClientId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            if (!model.Active || !model.CreateAccount) return new ActionResponse<bool> { WasSuccess = false, Message = "El cliente no tiene una cuenta activa." };
            if (!await HasEmailProviderAsync(owner.CorporationId!.Value)) return Fail<bool>(nameof(Resource.Generic_CorporationEmailProviderRequired));
            var user = await _users.GetUserByUserNameAsync(model.UserName);
            if (user == null) return new ActionResponse<bool> { WasSuccess = false, Message = "No existe una cuenta para este cliente." };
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
            var model = await _context.Clients.FirstOrDefaultAsync(x => x.ClientId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
            var identity = await _users.GetUserByUserNameAsync(model.UserName);
            if (identity != null)
            {
                var roles = await _context.UserRoleDetails.Where(x => x.UserId == identity.Id).ToListAsync();
                _context.UserRoleDetails.RemoveRange(roles);
                await _users.DeleteUser(model.UserName);
            }
            _context.Clients.Remove(model);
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
    private async Task<bool> IsValidDocumentTypeAsync(Guid? documentTypeId, int corporationId)
    {
        return documentTypeId.HasValue
            && await _context.DocumentTypes.AsNoTracking().AnyAsync(x =>
                x.DocumentTypeId == documentTypeId.Value &&
                x.CorporationId == corporationId);
    }
    private async Task<ActionResponse<Client>?> ValidateUniqueAccountAsync(string username, string email, Guid? currentId)
    {
        if (await _users.GetUserByUserNameAsync(username) != null && currentId == null) return Fail<Client>(nameof(Resource.Generic_UserNameAlreadyUsed));
        if (await _users.GetUserByEmailAsync(email) is User identity && (currentId == null || !string.Equals(identity.UserName, username, StringComparison.OrdinalIgnoreCase)))
            return Fail<Client>(nameof(Resource.Generic_EmailAlreadyUsed));
        bool usernameExists = await _context.Usuarios.AnyAsync(x => x.UserName == username) || await _context.Managers.AnyAsync(x => x.UserName == username) ||
                              await _context.Technicians.AnyAsync(x => x.UserName == username) || await _context.Clients.AnyAsync(x => x.UserName == username && (!currentId.HasValue || x.ClientId != currentId));
        if (usernameExists) return Fail<Client>(nameof(Resource.Generic_UserNameAlreadyUsed));
        bool emailExists = await _context.Usuarios.AnyAsync(x => x.Email == email) || await _context.Managers.AnyAsync(x => x.Email == email) ||
                           await _context.Technicians.AnyAsync(x => x.Email == email) || await _context.Clients.AnyAsync(x => x.Email == email && (!currentId.HasValue || x.ClientId != currentId));
        return emailExists ? Fail<Client>(nameof(Resource.Generic_EmailAlreadyUsed)) : null;
    }
    private async Task<bool> HasEmailProviderAsync(int corporationId) => await _context.EmailProviderSettings.AsNoTracking().AnyAsync(x => x.CorporationId == corporationId && x.Active && x.IsDefault);
    private async Task<Response> ActivateUserAsync(Client model, string frontUrl)
    {
        var user = await _users.AddUserUsuarioAsync(model.FirstName, model.LastName, model.UserName, model.Email, model.FullPhone,
            model.Address, "Client", model.CorporationId, model.Imagen ?? string.Empty, "Client", model.Active, UserType.Client);
        if (user == null) return new Response { IsSuccess = false, Message = _localizer[nameof(Resource.Generic_UserCreationFail)] };
        return await SendActivationEmailAsync(user, frontUrl);
    }
    private async Task<Response> SendActivationEmailAsync(User user, string frontUrl)
    {
        string token = await _users.GenerateEmailConfirmationTokenAsync(user);
        string link = $"{frontUrl}/api/accounts/ConfirmEmail?userid={user.Id}&token={token}";
        string subject = _localizer["AccountActivation_Subject"];
        string body = LocalizedEmailTemplateFactory.BuildAccountActivation(_localizer, user.FirstName, user.LastName, user.UserName, user.Pass, link);
        var provider = await _context.EmailProviderSettings.AsNoTracking().FirstOrDefaultAsync(x => x.CorporationId == user.CorporationId && x.Active && x.IsDefault);
        if (provider == null) return new Response { IsSuccess = false, Message = _localizer[nameof(Resource.Generic_CorporationEmailProviderRequired)] };
        return await _emailDelivery.SendAsync(new EmailDeliveryDTO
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
        });
    }
    private async Task<string> SaveImageAsync(string base64, string? currentName) => await _files.SaveImageAsync(Convert.FromBase64String(base64), currentName ?? $"{Guid.NewGuid()}.jpg", _images.ImgClient);
    private async Task RemoveImageAsync(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await _files.RemoveFileAsync(_images.ImgClient, name);
        }
    }
    private async Task<string> GetImageUrlAsync(string? name) => string.IsNullOrWhiteSpace(name) ? _images.ImgNoImage : await _files.GetBlobSasUrlAsync(name, _images.ImgClient, TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
