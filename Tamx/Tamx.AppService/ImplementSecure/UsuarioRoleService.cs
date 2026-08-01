using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesSecure;
using Tamx.Domain.EntitesSoftSec;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Tamx.DomainLogic.ItemsGeneric;

namespace Tamx.Services.ImplementSecure;

public class UsuarioRoleService : IUsuarioRoleService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transactionManager;
    private readonly IUserHelper _userHelper;
    private readonly HttpErrorHandler _httpErrorHandler;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enumMultilLanguage;

    public UsuarioRoleService(DataContext context, IHttpContextAccessor httpContextAccessor,
        ITransactionManager transactionManager, IUserHelper userHelper,
        HttpErrorHandler httpErrorHandler, IStringLocalizer localizer,
        IEnumMultilLanguageService enumMultilLanguage)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transactionManager = transactionManager;
        _userHelper = userHelper;
        _httpErrorHandler = httpErrorHandler;
        _localizer = localizer;
        _enumMultilLanguage = enumMultilLanguage;
    }

    public async Task<ActionResponse<IEnumerable<IntItemModel>>> ComboAsync()
    {
        try
        {
            List<IntItemModel> list = _enumMultilLanguage
                .GetEnumSelectList<UserTypeDTO>(nameof(Resource.Select_Role));

            return new ActionResponse<IEnumerable<IntItemModel>>
            {
                WasSuccess = true,
                Result = list
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<IEnumerable<IntItemModel>>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<IEnumerable<UsuarioRole>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null)
            {
                return new ActionResponse<IEnumerable<UsuarioRole>>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            var queryable = _context.UsuarioRoles
                .Where(x => x.UsuarioId == pagination.GuidId &&
                            x.CorporationId == authenticatedUser.CorporationId.Value)
                .AsQueryable();

            await _httpContextAccessor.HttpContext!.InsertParameterPagination(queryable, pagination.RecordsNumber);
            var modelo = await queryable.Paginate(pagination).ToListAsync();

            return new ActionResponse<IEnumerable<UsuarioRole>>
            {
                WasSuccess = true,
                Result = modelo
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<IEnumerable<UsuarioRole>>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<UsuarioRole>> GetAsync(Guid id, string username)
    {
        try
        {
            User authenticatedUser = await _userHelper.GetUserByUserNameAsync(username);
            if (authenticatedUser?.CorporationId == null)
            {
                return new ActionResponse<UsuarioRole>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
                };
            }

            var modelo = await _context.UsuarioRoles
                .FirstOrDefaultAsync(x => x.UsuarioRoleId == id &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (modelo == null)
            {
                return new ActionResponse<UsuarioRole>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }

            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = true,
                Result = modelo
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<UsuarioRole>(ex); // ✅ Manejo de errores automático
        }
    }

    public async Task<ActionResponse<UsuarioRole>> AddAsync(UsuarioRole modelo, string username)
    {
        User userAsp = await _userHelper.GetUserByUserNameAsync(username);
        if (userAsp == null)
        {
            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
            };
        }

        if (!userAsp.CorporationId.HasValue)
        {
            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
            };
        }

        if (!Enum.IsDefined(typeof(UserTypeDTO), (int)modelo.UserType))
        {
            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_InvalidModel)]
            };
        }

        var CurrentUser = await _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UsuarioId == modelo.UsuarioId &&
                                      x.CorporationId == userAsp.CorporationId.Value);
        if (CurrentUser == null)
        {
            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_IdNotFound)]
            };
        }

        var UserSystem = await _userHelper.GetUserByUserNameAsync(CurrentUser.UserName);
        if (UserSystem == null)
        {
            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_UserFail)]
            };
        }

        await _transactionManager.BeginTransactionAsync();
        try
        {
            modelo.CorporationId = userAsp.CorporationId.Value;
            _context.UsuarioRoles.Add(modelo);
            await _transactionManager.SaveChangesAsync();

            UserRoleDetails newUserRoleDetail = new()
            {
                UserId = UserSystem.Id,
                UserType = modelo.UserType
            };
            _context.UserRoleDetails.Add(newUserRoleDetail);
            await _userHelper.AddUserToRoleAsync(UserSystem, modelo.UserType.ToString());
            await _userHelper.AddUserClaims(modelo.UserType, UserSystem.UserName!);

            await _transactionManager.SaveChangesAsync();
            await _transactionManager.CommitTransactionAsync();

            return new ActionResponse<UsuarioRole>
            {
                WasSuccess = true,
                Result = modelo
            };
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<UsuarioRole>(ex); // ✅ Manejo de errores automático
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

        await _transactionManager.BeginTransactionAsync();
        try
        {
            var DataRemove = await _context.UsuarioRoles
                .FirstOrDefaultAsync(x => x.UsuarioRoleId == id &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (DataRemove == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }
            _context.UsuarioRoles.Remove(DataRemove);

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(x => x.UsuarioId == DataRemove.UsuarioId &&
                                          x.CorporationId == authenticatedUser.CorporationId.Value);
            if (usuario == null)
            {
                await _transactionManager.RollbackTransactionAsync();
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }

            var targetIdentityUser = await _userHelper.GetUserByUserNameAsync(usuario.UserName);
            if (targetIdentityUser == null)
            {
                await _transactionManager.RollbackTransactionAsync();
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserFail)]
                };
            }

            var registro = await _context.UserRoleDetails
                .FirstOrDefaultAsync(c => c.UserId == targetIdentityUser.Id &&
                                          c.UserType == DataRemove.UserType);
            await _userHelper.RemoveUserToRoleAsync(targetIdentityUser, DataRemove.UserType.ToString());
            await _userHelper.RemoveUserClaims(DataRemove.UserType, targetIdentityUser.UserName!);

            if (registro != null)
            {
                _context.UserRoleDetails.Remove(registro);
            }
            await _transactionManager.SaveChangesAsync();

            await _transactionManager.CommitTransactionAsync();

            return new ActionResponse<bool>
            {
                WasSuccess = true,
                Message = _localizer[nameof(Resource.Generic_Success)]
            };
        }
        catch (Exception ex)
        {
            await _transactionManager.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex); // ✅ Manejo de errores automático
        }
    }
}
