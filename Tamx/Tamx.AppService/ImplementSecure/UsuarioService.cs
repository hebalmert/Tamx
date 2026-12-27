using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.SecretProtection;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppInfra.UtilityTools;
using Tamx.AppService.InterfacesSecure;
using Tamx.AppService.ImplementEmails;
using Tamx.Domain.EntitesSoftSec;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesEmails;
using Tamx.DomainLogic.EntitiesEmailDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Tamx.xNotification.Interfaces;

namespace Tamx.Services.ImplementSecure;

public class UsuarioService : IUsuarioService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transactionManager;
    private readonly HttpErrorHandler _httpErrorHandler;
    private readonly IFileStorage _fileStorage;
    private readonly IUserHelper _userHelper;
    private readonly IEmailDeliveryService _emailDeliveryService;
    private readonly ISecretProtector _secretProtector;
    private readonly IUtilityTools _utilityTools;
    private readonly ImgSetting _imgOption;
    private readonly IStringLocalizer _localizer;

    public UsuarioService(DataContext context, IHttpContextAccessor httpContextAccessor, HttpErrorHandler httpErrorHandle,
        ITransactionManager transactionManager, IFileStorage fileStorage, IStringLocalizer localizer,
        IUserHelper userHelper, IEmailDeliveryService emailDeliveryService, ISecretProtector secretProtector,
        IUtilityTools utilityTools, IOptions<ImgSetting> ImgOption)
    {
        _context = context;
        _httpErrorHandler = httpErrorHandle;
        _httpContextAccessor = httpContextAccessor;
        _transactionManager = transactionManager;
        _fileStorage = fileStorage;
        _userHelper = userHelper;
        _emailDeliveryService = emailDeliveryService;
        _secretProtector = secretProtector;
        _utilityTools = utilityTools;
        _imgOption = ImgOption.Value;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
            {
                return new ActionResponse<IEnumerable<GuidItemModel>>
                {
                    WasSuccess = false,
                    Message = "Problemas de Validacion de Usuario"
                };
            }
            var ListModel = await _context.Usuarios
                .Where(x => x.Active && x.CorporationId == user.CorporationId)
                .Select(x => new GuidItemModel { Value = x.UsuarioId, Name = x.FirstName + " " + x.LastName })
                .OrderBy(x => x.Name)
                .ToListAsync();
            ListModel.Insert(0, new GuidItemModel
            {
                Value = Guid.Empty,
                Name = _localizer[nameof(Resource.Select_Usuario)]
            });


            return new ActionResponse<IEnumerable<GuidItemModel>>
            {
                WasSuccess = true,
                Result = ListModel
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<IEnumerable<GuidItemModel>>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<IEnumerable<Usuario>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User? user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
            {
                return new ActionResponse<IEnumerable<Usuario>>
                {
                    WasSuccess = false,
                    Message = "Problemas para Conseguir el Usuario"
                };
            }
            var queryable = _context.Usuarios.Include(x => x.UsuarioRoles).Where(x => x.CorporationId == user.CorporationId).AsQueryable();

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                var filter = pagination.Filter.Trim();
                queryable = queryable.Where(u =>
                    EF.Functions.Like(u.FirstName, $"%{filter}%") ||
                    EF.Functions.Like(u.LastName, $"%{filter}%") ||
                    EF.Functions.Like(u.FirstName + " " + u.LastName, $"%{filter}%")
                );
            }
            await _httpContextAccessor.HttpContext!.InsertParameterPagination(queryable, pagination.RecordsNumber);
            var modelo = await queryable.OrderBy(x => x.FirstName).Paginate(pagination).ToListAsync();

            var nombres = modelo.Select(x => x.UserName).ToList();
            var conDosPasos = await _context.Users
                .AsNoTracking()
                .Where(x => x.CorporationId == user.CorporationId && x.UserName != null && nombres.Contains(x.UserName) && x.TwoFactorEnabled)
                .Select(x => x.UserName!)
                .ToListAsync();

            foreach (var option in modelo)
            {
                option.TwoFactorEnabled = conDosPasos.Contains(option.UserName);
            }

            await Task.WhenAll(modelo.Select(async option =>
            {
                if (!string.IsNullOrWhiteSpace(option.Photo))
                {
                    var FileResult = await _fileStorage.GetBlobSasUrlAsync(option.Photo, _imgOption.ImgUsuario, TimeSpan.FromMinutes(3));
                    option.ImageFullPath = FileResult;
                }
                else
                {
                    option.ImageFullPath = _imgOption.ImgNoImage;
                }
            }));

            return new ActionResponse<IEnumerable<Usuario>>
            {
                WasSuccess = true,
                Result = modelo
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<IEnumerable<Usuario>>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<Usuario>> GetAsync(Guid id, string username)
    {
        try
        {
            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null)
            {
                return new ActionResponse<Usuario>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            var modelo = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioId == id &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (modelo == null)
            {
                return new ActionResponse<Usuario>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }

            if (!string.IsNullOrWhiteSpace(modelo.Photo))
            {
                var FileResult = await _fileStorage.GetBlobSasUrlAsync(modelo.Photo, _imgOption.ImgUsuario, TimeSpan.FromMinutes(2));
                modelo.ImageFullPath = FileResult;
            }
            else
            {
                modelo.ImageFullPath = _imgOption.ImgNoImage;
            }

            modelo.Roles = await _context.UsuarioRoles
                .Where(x => x.UsuarioId == modelo.UsuarioId)
                .Select(x => x.UserType)
                .ToListAsync();

            return new ActionResponse<Usuario>
            {
                WasSuccess = true,
                Result = modelo
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<Usuario>(ex); // ✅ Manejo de errores automático
        }
    }

    //Para avisar en pantalla antes de guardar
    public async Task<ActionResponse<UserAccountCheckDTO>> CheckAccountAsync(string? userName, string? email, Guid? id, string username)
    {
        try
        {
            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null) return Fail<UserAccountCheckDTO>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Usuario? current = id == null
                ? null
                : await _context.Usuarios
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.UsuarioId == id && x.CorporationId == authenticatedUser.CorporationId.Value);

            return Success(await CheckTakenAsync(userName, email, current));
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<UserAccountCheckDTO>(ex);
        }
    }

    public async Task<ActionResponse<IEnumerable<RoleOptionDTO>>> RoleOptionsAsync()
    {
        try
        {
            List<RoleOptionDTO> list = Enum.GetValues<UserTypeDTO>()
                .Select(role => new RoleOptionDTO
                {
                    Value = (int)role,
                    Name = _localizer[$"UserTypeDTO_{role}"],
                    Description = _localizer[$"RoleDesc_{role}"]
                })
                .ToList();

            return Success<IEnumerable<RoleOptionDTO>>(list);
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<IEnumerable<RoleOptionDTO>>(ex);
        }
    }

    public async Task<ActionResponse<Usuario>> UpdateAsync(Usuario modelo, string urlFront, string username)
    {
        if (modelo == null || modelo.UsuarioId == Guid.Empty) return Fail<Usuario>(_localizer[nameof(Resource.Generic_InvalidId)]);

        string? newPhoto = null;
        try
        {
            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null) return Fail<Usuario>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            Usuario? currentModel = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioId == modelo.UsuarioId &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (currentModel == null) return Fail<Usuario>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            // Nunca se confia en los campos de pertenencia recibidos desde el Front.
            modelo.CorporationId = currentModel.CorporationId;
            modelo.UserName = currentModel.UserName;
            modelo.Photo = currentModel.Photo;
            modelo.UsuarioRoles = null;

            string? error = await ValidateAsync(modelo, currentModel);
            if (error != null) return Fail<Usuario>(error);

            //Nadie se quita a si mismo el rol de administrador: quedaria por fuera
            bool isSelf = string.Equals(currentModel.UserName, username, StringComparison.OrdinalIgnoreCase);
            if (isSelf && !modelo.Roles.Contains(UserType.Administrator) &&
                await _context.UsuarioRoles.AnyAsync(x => x.UsuarioId == modelo.UsuarioId && x.UserType == UserType.Administrator))
            {
                return Fail<Usuario>(_localizer[nameof(Resource.Usuario_KeepAdmin)]);
            }

            await _transactionManager.BeginTransactionAsync();

            if (!string.IsNullOrEmpty(modelo.ImgBase64))
            {
                string guid = modelo.Photo ?? Guid.NewGuid().ToString() + ".jpg";
                if (modelo.Photo == null) newPhoto = guid;
                modelo.Photo = await _fileStorage.SaveImageAsync(Convert.FromBase64String(modelo.ImgBase64), guid, _imgOption.ImgUsuario);
            }
            _context.Usuarios.Update(modelo);
            await _transactionManager.SaveChangesAsync();

            User identity = await _userHelper.GetUserByUserNameAsync(modelo.UserName);
            bool created = false;
            if (identity != null)
            {
                identity.FirstName = modelo.FirstName;
                identity.LastName = modelo.LastName;
                identity.PhoneNumber = modelo.FullPhone;
                identity.Email = modelo.Email;
                identity.PhotoUser = modelo.Photo;
                identity.JobPosition = modelo.Job!;
                identity.Active = modelo.Active;

                IdentityResult result = await _userHelper.UpdateUserAsync(identity);
                if (!result.Succeeded) return await UndoAsync(newPhoto, nameof(Resource.Generic_UserCreationFail));
            }
            else if (modelo.Active)
            {
                identity = await CreateIdentityAsync(modelo);
                if (identity == null) return await UndoAsync(newPhoto, nameof(Resource.Generic_UserCreationFail));
                created = true;
            }

            await SyncRolesAsync(modelo, identity);

            //El correo se envia de ultimo, cuando ya todo lo demas quedo bien
            if (created && !(await SendActivationEmailAsync(identity!, urlFront)).IsSuccess)
                return await UndoAsync(newPhoto, nameof(Resource.Generic_UserCreationFail));

            await _transactionManager.CommitTransactionAsync();
            modelo.UsuarioRoles = null;

            return Success(modelo);
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync();
            await RemovePhotoAsync(newPhoto);
            return await _httpErrorHandler.HandleErrorAsync<Usuario>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<Usuario>> AddAsync(Usuario modelo, string urlFront, string username)
    {
        string? newPhoto = null;
        try
        {
            User user = await _userHelper.GetUserByUserNameAsync(username);
            if (user?.CorporationId == null) return Fail<Usuario>(_localizer[nameof(Resource.Generic_AuthIdFail)]);

            // La Corporation debe tener un proveedor predeterminado, activo y configurado
            // antes de crear usuarios que requieran correo de activacion.
            bool hasValidEmailProvider = await _context.EmailProviderSettings
                .AsNoTracking()
                .AnyAsync(provider =>
                    provider.CorporationId == user.CorporationId.Value &&
                    provider.Active &&
                    provider.IsDefault &&
                    (
                        (provider.ProviderType == EmailProviderType.SendGrid &&
                         provider.SendGridApiKeyEncrypted != null &&
                         provider.SendGridApiKeyEncrypted != string.Empty) ||
                        (provider.ProviderType == EmailProviderType.Gmail &&
                         provider.SmtpHost != null &&
                         provider.SmtpHost != string.Empty &&
                         provider.SmtpPort.HasValue &&
                         provider.SmtpPort.Value > 0 &&
                         provider.SmtpPasswordEncrypted != null &&
                         provider.SmtpPasswordEncrypted != string.Empty)
                    ));
            if (!hasValidEmailProvider) return Fail<Usuario>(_localizer[nameof(Resource.Generic_CorporationEmailProviderRequired)]);

            modelo.UsuarioId = Guid.Empty;
            modelo.CorporationId = user.CorporationId.Value;
            modelo.UsuarioRoles = null;

            string? error = await ValidateAsync(modelo, null);
            if (error != null) return Fail<Usuario>(error);

            await _transactionManager.BeginTransactionAsync();

            if (!string.IsNullOrEmpty(modelo.ImgBase64))
            {
                newPhoto = Guid.NewGuid().ToString() + ".jpg";
                modelo.Photo = await _fileStorage.SaveImageAsync(Convert.FromBase64String(modelo.ImgBase64), newPhoto, _imgOption.ImgUsuario);
            }
            _context.Usuarios.Add(modelo);
            await _transactionManager.SaveChangesAsync();

            User? identity = null;
            if (modelo.Active)
            {
                identity = await CreateIdentityAsync(modelo);
                if (identity == null) return await UndoAsync(newPhoto, nameof(Resource.Generic_UserCreationFail));
            }

            await SyncRolesAsync(modelo, identity);

            //El correo se envia de ultimo, cuando ya todo lo demas quedo bien
            if (identity != null && !(await SendActivationEmailAsync(identity, urlFront)).IsSuccess)
                return await UndoAsync(newPhoto, nameof(Resource.Generic_UserCreationFail));

            await _transactionManager.CommitTransactionAsync();
            modelo.UsuarioRoles = null;

            return Success(modelo);
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync();
            await RemovePhotoAsync(newPhoto);
            return await _httpErrorHandler.HandleErrorAsync<Usuario>(ex); // ✅ Manejo de errores automático
        }
    }

    //current es el registro guardado; null cuando se esta creando
    private async Task<string?> ValidateAsync(Usuario modelo, Usuario? current)
    {
        if (!PhoneParts.IsComplete(modelo.CodeCountry, modelo.CodeNumber, modelo.PhoneNumber))
            return _localizer[nameof(Resource.Validation_PhoneParts)];

        if (modelo.Roles.Any(role => !Enum.IsDefined(typeof(UserTypeDTO), (int)role)))
            return _localizer[nameof(Resource.Generic_InvalidModel)];

        if (!await _context.Workshops.AnyAsync(x => x.WorkshopId == modelo.WorkshopId && x.CorporationId == modelo.CorporationId))
            return _localizer[nameof(Resource.Workshop_Required)];
        modelo.Workshop = null;

        UserAccountCheckDTO check = await CheckTakenAsync(modelo.UserName, modelo.Email, current);
        if (check.UserNameTaken) return _localizer[nameof(Resource.Generic_UserNameAlreadyUsed)];
        if (check.EmailTaken) return _localizer[nameof(Resource.Generic_EmailAlreadyUsed)];

        return null;
    }

    //Se revisa Identity y tambien las tablas: un inactivo todavia no tiene cuenta, pero ya aparto su nombre y su correo
    private async Task<UserAccountCheckDTO> CheckTakenAsync(string? userName, string? email, Usuario? current)
    {
        UserAccountCheckDTO check = new();
        Guid currentId = current?.UsuarioId ?? Guid.Empty;

        //El nombre de usuario no cambia al editar
        if (current == null && !string.IsNullOrWhiteSpace(userName))
        {
            check.UserNameTaken = await _userHelper.GetUserByUserNameAsync(userName) != null
                || await _context.Usuarios.AnyAsync(x => x.UserName == userName)
                || await _context.Managers.AnyAsync(x => x.UserName == userName)
                || await _context.Technicians.AnyAsync(x => x.UserName == userName)
                || await _context.Clients.AnyAsync(x => x.UserName == userName);
        }

        bool sameEmail = string.Equals(current?.Email, email, StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(email) && !sameEmail)
        {
            User identity = await _userHelper.GetUserByEmailAsync(email);
            check.EmailTaken = (identity != null && !string.Equals(identity.UserName, current?.UserName, StringComparison.OrdinalIgnoreCase))
                || await _context.Usuarios.AnyAsync(x => x.Email == email && x.UsuarioId != currentId)
                || await _context.Managers.AnyAsync(x => x.Email == email)
                || await _context.Technicians.AnyAsync(x => x.Email == email)
                || await _context.Clients.AnyAsync(x => x.Email == email);
        }

        return check;
    }

    //Deja los roles como quedaron marcados. Sin cuenta todavia, se guardan para cuando se active
    private async Task SyncRolesAsync(Usuario modelo, User? identity)
    {
        List<UsuarioRole> stored = await _context.UsuarioRoles
            .Where(x => x.UsuarioId == modelo.UsuarioId && x.CorporationId == modelo.CorporationId)
            .ToListAsync();
        List<UserType> wanted = modelo.Roles.Distinct().ToList();
        List<UsuarioRole> removed = stored.Where(x => !wanted.Contains(x.UserType)).ToList();

        _context.UsuarioRoles.RemoveRange(removed);
        foreach (UserType role in wanted.Where(role => stored.All(x => x.UserType != role)))
        {
            _context.UsuarioRoles.Add(new UsuarioRole { UsuarioId = modelo.UsuarioId, UserType = role, CorporationId = modelo.CorporationId });
        }
        await _transactionManager.SaveChangesAsync();

        if (identity == null) return;

        List<UserRoleDetails> details = await _context.UserRoleDetails
            .Where(x => x.UserId == identity.Id)
            .ToListAsync();

        foreach (UsuarioRole item in removed)
        {
            if (await _userHelper.IsUserInRoleAsync(identity, item.UserType.ToString()))
            {
                await _userHelper.RemoveUserToRoleAsync(identity, item.UserType.ToString());
                await _userHelper.RemoveUserClaims(item.UserType, identity.UserName!);
            }
            _context.UserRoleDetails.RemoveRange(details.Where(x => x.UserType == item.UserType));
        }

        foreach (UserType role in wanted)
        {
            if (!await _userHelper.IsUserInRoleAsync(identity, role.ToString()))
            {
                await _userHelper.AddUserToRoleAsync(identity, role.ToString());
                await _userHelper.AddUserClaims(role, identity.UserName!);
            }
            if (details.All(x => x.UserType != role))
            {
                _context.UserRoleDetails.Add(new UserRoleDetails { UserId = identity.Id, UserType = role });
            }
        }
        await _transactionManager.SaveChangesAsync();
    }

    private async Task<ActionResponse<Usuario>> UndoAsync(string? newPhoto, string message)
    {
        await _transactionManager.RollbackTransactionAsync();
        await RemovePhotoAsync(newPhoto);

        return Fail<Usuario>(_localizer[message]);
    }

    //Solo la foto que se acaba de subir: la que ya tenia se conserva
    private async Task RemovePhotoAsync(string? photo)
    {
        if (photo != null) await _fileStorage.RemoveFileAsync(_imgOption.ImgUsuario, photo);
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };

    public async Task<ActionResponse<bool>> ResendActivationEmailAsync(Guid id, string urlFront, string username)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_InvalidId)]
                };
            }

            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            var modelo = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UsuarioId == id &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (modelo == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }

            if (!modelo.Active)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "El Usuario no esta activo."
                };
            }

            User user = await _userHelper.GetUserByUserNameAsync(modelo.UserName);
            if (user == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "No existe un usuario creado para este registro."
                };
            }

            if (user.EmailConfirmed)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "La cuenta de este Usuario ya fue confirmada."
                };
            }

            var password = _utilityTools.GeneratePass(8);
            var resetToken = await _userHelper.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userHelper.ResetPasswordAsync(user, resetToken, password);
            if (!resetResult.Succeeded)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "No se pudo generar una nueva clave temporal para el usuario."
                };
            }

            user.Pass = password;
            user.Active = true;

            var updateResult = await _userHelper.UpdateUserAsync(user);
            if (!updateResult.Succeeded)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = "No se pudo activar el usuario para reenviar el correo."
                };
            }

            Response response = await SendActivationEmailAsync(user, urlFront);
            if (!response.IsSuccess)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = response.Message ?? "No se pudo enviar el correo de activacion."
                };
            }

            return new ActionResponse<bool>
            {
                WasSuccess = true,
                Result = true
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
        if (authenticatedUser?.CorporationId == null)
        {
            return new ActionResponse<bool>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
            };
        }

        try
        {
            var DataRemove = await _context.Usuarios
                .FirstOrDefaultAsync(x => x.UsuarioId == id &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (DataRemove == null) return Fail<bool>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            await _transactionManager.BeginTransactionAsync();

            //Los roles se van con el usuario
            List<UsuarioRole> roles = await _context.UsuarioRoles
                .Where(x => x.UsuarioId == DataRemove.UsuarioId)
                .ToListAsync();
            _context.UsuarioRoles.RemoveRange(roles);
            _context.Usuarios.Remove(DataRemove);
            await _transactionManager.SaveChangesAsync();

            await _userHelper.DeleteUser(DataRemove.UserName);
            await _transactionManager.CommitTransactionAsync();

            //La foto se borra cuando el registro ya quedo eliminado
            if (DataRemove.Photo is not null && !await _fileStorage.RemoveFileAsync(_imgOption.ImgUsuario, DataRemove.Photo))
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = true,
                    Message = _localizer[nameof(Resource.Generic_RecordDeletedNoImage)]
                };
            }

            return Success(true);
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex); // ✅ Manejo de errores automático
        }
    }

    private async Task<User> CreateIdentityAsync(Usuario modelo)
    {
        return await _userHelper.AddUserUsuarioSoftAsync(modelo.FirstName, modelo.LastName, modelo.UserName, modelo.Email,
            modelo.FullPhone, modelo.Address!, modelo.Job!, modelo.CorporationId, modelo.Photo!, "UsuarioSoftware", modelo.Active);
    }

    private async Task<Response> SendActivationEmailAsync(User user, string urlFront)
    {
        //Envio de Correo con Token de seguridad para Verificar el correo
        string myToken = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
        // Construir la URL sin `Url.Action`
        string tokenLink = $"{urlFront}/api/accounts/ConfirmEmail?userid={user.Id}&token={myToken}";

        string subject = _localizer["AccountActivation_Subject"];
        string body = LocalizedEmailTemplateFactory.BuildAccountActivation(_localizer, user.FirstName, user.LastName, user.UserName, user.Pass, tokenLink);

        Response response = await SendCorporateEmailAsync(user, subject, body);
        if (response.IsSuccess == false)
        {
            return response;
        }
        return response;
    }

    private async Task<Response> SendCorporateEmailAsync(User user, string subject, string body)
    {
        if (!user.CorporationId.HasValue)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "El usuario no tiene corporacion asignada para enviar el correo."
            };
        }

        EmailProviderSetting? provider = await _context.EmailProviderSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CorporationId == user.CorporationId.Value &&
                                      x.Active &&
                                      x.IsDefault);

        if (provider == null)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "La corporacion no tiene proveedor de correo default activo."
            };
        }

        var model = new EmailDeliveryDTO
        {
            ProviderType = provider.ProviderType,
            SendGridApiKey = _secretProtector.Unprotect(provider.SendGridApiKeyEncrypted),
            SmtpHost = provider.SmtpHost,
            SmtpPort = provider.SmtpPort ?? 0,
            SmtpUseSsl = provider.SmtpUseSsl,
            SmtpUser = provider.SmtpUser,
            SmtpPassword = _secretProtector.Unprotect(provider.SmtpPasswordEncrypted),
            FromEmail = provider.FromEmail,
            FromName = provider.FromName,
            To = user.Email!,
            NameTo = $"{user.FirstName} {user.LastName}",
            Subject = subject,
            Body = body
        };

        return await _emailDeliveryService.SendAsync(model);
    }
}
