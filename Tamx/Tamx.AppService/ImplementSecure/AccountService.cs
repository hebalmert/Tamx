using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesSecure;
using Tamx.Domain.EntitesSoftSec;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Tamx.xNotification.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace Tamx.Services.ImplementSecure;

public class AccountService : IAccountService
{
    private readonly DataContext _context;
    private readonly IUserHelper _userHelper;
    private readonly IEmailHelper _emailHelper;
    private readonly IStringLocalizer _localizer;
    private readonly IFileStorage _fileStorage;
    private readonly JwtKeySetting _jwtOption;
    private readonly ImgSetting _imgOption;
    private readonly ITransactionManager _transaction;
    private readonly HttpErrorHandler _errors;

    public AccountService(DataContext context, IUserHelper userHelper,
        IEmailHelper emailHelper, IOptions<ImgSetting> ImgOption,
        IOptions<JwtKeySetting> jwtOption, IStringLocalizer localizer,
        IFileStorage fileStorage, ITransactionManager transaction, HttpErrorHandler errors)
    {
        _context = context;
        _userHelper = userHelper;
        _emailHelper = emailHelper;
        _localizer = localizer;
        _fileStorage = fileStorage;
        _jwtOption = jwtOption.Value;
        _imgOption = ImgOption.Value;
        _transaction = transaction;
        _errors = errors;
    }

    public async Task<ActionResponse<TokenDTO>> LoginAsync(LoginDTO modelo)
    {
        try
        {
            string? imgUsuario = string.Empty;
            string? ImagenDefault = _imgOption.ImgNoImage;
            string BaseUrl = _imgOption.ImgBaseUrl;

            var result = await _userHelper.LoginAsync(modelo);

            //RequiresTwoFactor: la CLAVE fue correcta y falta el segundo paso. Pasa por las
            //mismas validaciones de siempre y mas abajo se le pide el codigo.
            if (result.Succeeded || result.RequiresTwoFactor)
            {
                //Consulto User de IdentityUser
                var user = await _userHelper.GetUserByUserNameAsync(modelo.UserName);
                if (!user.Active)
                {
                    return new ActionResponse<TokenDTO>
                    {
                        WasSuccess = false,
                        Message = _localizer[nameof(Resource.Generic_UserInactive)]
                    };
                }
                var RolesUsuario = _context.UserRoleDetails.Where(c => c.UserId == user.Id).ToList();
                if (RolesUsuario.Count == 0)
                {
                    return new ActionResponse<TokenDTO>
                    {
                        WasSuccess = false,
                        Message = _localizer[nameof(Resource.Generic_UserNoRoleAssigned)]
                    };
                }
                var RolUsuario = RolesUsuario.FirstOrDefault(c => c.UserType == UserType.Admin);
                if (RolUsuario == null)
                {
                    var CheckCorporation = await _context.Corporations.FirstOrDefaultAsync(x => x.CorporationId == user.CorporationId);
                    DateTime hoy = DateTime.Today;
                    DateTime current = CheckCorporation!.DateEnd;
                    if (!CheckCorporation.Active)
                    {
                        return new ActionResponse<TokenDTO>
                        {
                            WasSuccess = false,
                            Message = _localizer[nameof(Resource.Generic_CorporationInactive)]
                        };
                    }
                    if (current <= hoy)
                    {
                        return new ActionResponse<TokenDTO>
                        {
                            WasSuccess = false,
                            Message = _localizer[nameof(Resource.Generic_PlanExpired)]
                        };
                    }

                    switch (user.UserFrom)
                    {
                        case "Manager":
                            if (!string.IsNullOrWhiteSpace(user.PhotoUser))
                            {
                                var FileResult = await _fileStorage.GetFileBase64Async(user.PhotoUser, _imgOption.ImgManager);
                                imgUsuario = FileResult!.Base64;
                            }
                            else
                            {
                                imgUsuario = ImagenDefault;
                            }
                            break;

                        case "UsuarioSoftware":
                            if (!string.IsNullOrWhiteSpace(user.PhotoUser))
                            {
                                var FileResult = await _fileStorage.GetFileBase64Async(user.PhotoUser, _imgOption.ImgUsuario);
                                imgUsuario = FileResult!.Base64;
                            }
                            else
                            {
                                imgUsuario = ImagenDefault;
                            }
                            break;
                    }
                }
                //Ya paso todo lo demas: ahora se le pide demostrar que es esta persona
                if (user.TwoFactorEnabled)
                {
                    if (string.IsNullOrWhiteSpace(modelo.Code))
                    {
                        return new ActionResponse<TokenDTO>
                        {
                            WasSuccess = true,
                            Result = new TokenDTO { RequiresTwoFactor = true }
                        };
                    }

                    if (!await _userHelper.VerifyTwoFactorCodeAsync(user, modelo.Code))
                    {
                        //Cuenta como intento fallido: sin esto se podrian probar codigos sin limite
                        await _userHelper.AccessFailedAsync(user);

                        return new ActionResponse<TokenDTO>
                        {
                            WasSuccess = false,
                            Message = _localizer[nameof(Resource.TwoFa_CodeInvalid)]
                        };
                    }

                    await _userHelper.ResetAccessFailedAsync(user);
                }

                return new ActionResponse<TokenDTO>
                {
                    WasSuccess = true,
                    Result = await BuildToken(user, imgUsuario!)
                };
            }

            if (result.IsLockedOut)
            {
                return new ActionResponse<TokenDTO>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserBlocked)]
                };
            }

            if (result.IsNotAllowed)
            {
                return new ActionResponse<TokenDTO>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_AccessDenied)]
                };
            }

            return new ActionResponse<TokenDTO>
            {
                WasSuccess = false,
                Message = _localizer[nameof(Resource.Generic_InvalidCredentials)]
            };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<TokenDTO>(exception);
        }
    }

    public async Task<ActionResponse<string>> CreateRefreshTokenAsync(string userName)
    {
        try
        {
            // Validacion del usuario dueno de la sesion
            User user = await _userHelper.GetUserByUserNameAsync(userName);
            if (user is null || !user.Active)
            {
                return Denied<string>();
            }

            // El valor plano viaja en la cookie; en la base solo queda su hash
            string value = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            await _transaction.BeginTransactionAsync();
            _context.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                Token = Hash(value),
                Expiration = DateTime.UtcNow.AddDays(_jwtOption.RefreshTokenExpirationDays)
            });
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return new ActionResponse<string>
            {
                WasSuccess = true,
                Result = value
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<string>(exception);
        }
    }

    public async Task<ActionResponse<RefreshSessionDTO>> RefreshTokenAsync(string refreshToken)
    {
        try
        {
            // Se busca por el hash: el token plano nunca se guarda
            string hash = Hash(refreshToken);
            RefreshToken? saved = await _context.RefreshTokens
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Token == hash);

            if (saved is null || saved.IsRevoked || saved.Expiration <= DateTime.UtcNow || !saved.User.Active)
            {
                return Denied<RefreshSessionDTO>();
            }

            // Las mismas validaciones del login: roles y vigencia de la corporacion
            var roles = await _context.UserRoleDetails
                .Where(item => item.UserId == saved.UserId)
                .ToListAsync();

            if (roles.Count == 0)
            {
                return Denied<RefreshSessionDTO>();
            }

            if (!roles.Any(item => item.UserType == UserType.Admin))
            {
                var corporation = await _context.Corporations
                    .FirstOrDefaultAsync(item => item.CorporationId == saved.User.CorporationId);

                if (corporation is null || !corporation.Active || corporation.DateEnd <= DateTime.Today)
                {
                    return Denied<RefreshSessionDTO>();
                }
            }

            // Rotacion: el token usado se anula y se emite uno nuevo
            await _transaction.BeginTransactionAsync();
            saved.IsRevoked = true;
            string next = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            _context.RefreshTokens.Add(new RefreshToken
            {
                UserId = saved.UserId,
                Token = Hash(next),
                Expiration = DateTime.UtcNow.AddDays(_jwtOption.RefreshTokenExpirationDays)
            });
            await _transaction.SaveChangesAsync();

            //El token de acceso se arma antes del commit: si falla, la sesion anterior sigue valida
            TokenDTO access = await BuildToken(saved.User, null, false);
            await _transaction.CommitTransactionAsync();

            return new ActionResponse<RefreshSessionDTO>
            {
                WasSuccess = true,
                Result = new RefreshSessionDTO
                {
                    AccessToken = access,
                    RefreshToken = next
                }
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<RefreshSessionDTO>(exception);
        }
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken)
    {
        await _transaction.BeginTransactionAsync();
        try
        {
            string hash = Hash(refreshToken);
            RefreshToken? saved = await _context.RefreshTokens
                .FirstOrDefaultAsync(item => item.Token == hash && !item.IsRevoked);

            if (saved is not null)
            {
                saved.IsRevoked = true;
                await _transaction.SaveChangesAsync();
            }

            await _transaction.CommitTransactionAsync();
        }
        catch (Exception)
        {
            //El controlador responde el error; aqui solo se asegura que no quede a medias
            await _transaction.RollbackTransactionAsync();
            throw;
        }
    }

    private ActionResponse<T> Denied<T>()
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[nameof(Resource.Generic_AccessDenied)]
        };
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty)));
    }

    public async Task<ActionResponse<bool>> RecoverPasswordAsync(RecoveryPassDTO modelo, string frontUrl)
    {
        try
        {
            var email = modelo.Email.Trim();
            var userName = modelo.UserName.Trim();

            var user = await _userHelper.GetUserByUserNameAsync(userName);
            if (user == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_RegisterNotFound)]
                };
            }

            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_IdNotFound)]
                };
            }

            Response response = await SendRecoverEmailAsync(user, frontUrl);
            if (response.IsSuccess)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = true,
                    Message = response.Message
                };
            }

            return new ActionResponse<bool>
            {
                WasSuccess = false,
                Message = response.Message
            };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<bool>> ResetPasswordAsync(ResetPasswordDTO modelo)
    {
        try
        {
            var email = modelo.Email.Trim();
            var userName = modelo.UserName.Trim();

            var user = await _userHelper.GetUserByUserNameAsync(userName);
            if (user == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserFail)]
                };
            }

            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserFail)]
                };
            }

            await _transaction.BeginTransactionAsync();
            var result = await _userHelper.ResetPasswordAsync(user, modelo.Token, modelo.NewPassword);
            if (result.Succeeded) await _transaction.CommitTransactionAsync();
            else await _transaction.RollbackTransactionAsync();
            if (result.Succeeded)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = true,
                    Message = _localizer[nameof(Resource.Generic_Success)]
                };
            }
            return new ActionResponse<bool>
            {
                WasSuccess = false,
                Message = result.Errors.FirstOrDefault()!.Description
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<bool>> ChangePasswordAsync(ChangePasswordDTO modelo, string UserName)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(UserName);
            if (user == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserFail)]
                };
            }

            await _transaction.BeginTransactionAsync();
            var result = await _userHelper.ChangePasswordAsync(user, modelo.CurrentPassword, modelo.NewPassword);
            if (result.Succeeded) await _transaction.CommitTransactionAsync();
            else await _transaction.RollbackTransactionAsync();
            if (!result.Succeeded)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = result.Errors.FirstOrDefault()!.Description
                };
            }

            return new ActionResponse<bool>
            {
                WasSuccess = true,
                Message = _localizer[nameof(Resource.Generic_Success)]
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<bool>> ConfirmEmailAsync(string userId, string token)
    {
        try
        {
            var user = await _userHelper.GetUserByIdAsync(new Guid(userId));
            if (user == null)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = _localizer[nameof(Resource.Generic_UserFail)]
                };
            }

            await _transaction.BeginTransactionAsync();
            var result = await _userHelper.ConfirmEmailAsync(user, token);
            if (result.Succeeded) await _transaction.CommitTransactionAsync();
            else await _transaction.RollbackTransactionAsync();
            if (!result.Succeeded)
            {
                return new ActionResponse<bool>
                {
                    WasSuccess = false,
                    Message = result.Errors.FirstOrDefault()!.Description
                };
            }

            return new ActionResponse<bool>
            {
                WasSuccess = true,
                Message = _localizer[nameof(Resource.Generic_Success)]
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private async Task<Response> SendRecoverEmailAsync(User user, string frontUrl)
    {
        var myToken = await _userHelper.GeneratePasswordResetTokenAsync(user);
        var encodedToken = HttpUtility.UrlEncode(myToken);
        // Construir la URL sin `Url.Action`
        string tokenLink = $"{frontUrl}/api/accounts/ResetPassword?token={encodedToken}";

        string subject = _localizer["PasswordRecovery_Subject"];
        string body = Tamx.AppService.ImplementEmails.LocalizedEmailTemplateFactory.BuildPasswordRecovery(_localizer, user.FirstName, user.LastName, tokenLink);

        Response response = await _emailHelper.ConfirmarCuenta(user.Email!, $"{user.FirstName} {user.LastName}", subject, body);
        if (response.IsSuccess == false)
        {
            return response;
        }
        return response;
    }

    private async Task<TokenDTO> BuildToken(User user, string? imgUsuario, bool includeImages = true)
    {
        string NomCompa;
        string? LogoCompa;
        var RolesUsuario = _context.UserRoleDetails.Where(c => c.UserId == user.Id).ToList();
        var RolUsuario = RolesUsuario.Where(c => c.UserType == UserType.Admin).FirstOrDefault();
        if (RolUsuario != null)
        {
            //TODO: Cambio de Path para Imagenes
            NomCompa = "Nexxtplanet";
            LogoCompa = _imgOption.LogoSoftware;
            imgUsuario = _imgOption.LogoSoftware;
        }
        else
        {
            var compname = _context.Corporations.FirstOrDefault(x => x.CorporationId == user.CorporationId);
            NomCompa = compname!.Name!;
            if (includeImages && !string.IsNullOrWhiteSpace(compname.Imagen))
            {
                var FileResult = await _fileStorage.GetFileBase64Async(compname.Imagen, _imgOption.ImgCorporation);
                LogoCompa = FileResult!.Base64;
            }
            else
            {
                LogoCompa = _imgOption.LogoSoftware;
            }
        }
        var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName!),
                new Claim("FirstName", user.FirstName),
                new Claim("LastName", user.LastName),
                new Claim("CorpName", NomCompa)
            };
        // Solo agregar el CorporateId si el usuario NO es Admin
        if (RolUsuario == null && user.CorporationId.HasValue)
        {
            claims.Add(new Claim("CorporateId", user.CorporationId.Value.ToString()));
        }

        // Agregar los roles del usuario a los claims
        foreach (var item in RolesUsuario)
        {
            claims.Add(new Claim(ClaimTypes.Role, item.UserType.ToString()!));
        }
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOption.jwtKey!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiration = DateTime.UtcNow.AddMinutes(_jwtOption.ExpirationMinutes);
        var token = new JwtSecurityToken(
            issuer: null,
            audience: null,
            claims: claims,
            expires: expiration,
            signingCredentials: credentials);

        return new TokenDTO
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiration = expiration,
            PhotoBase64 = imgUsuario,
            LogoBase64 = LogoCompa
        };
    }
}
