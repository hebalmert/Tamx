using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tamx.AppInfra.UtilityTools;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.EnumTypes;
using System.Security.Claims;

namespace Tamx.AppInfra.UserHelper;

public class UserHelper : IUserHelper
{
    private readonly DataContext _context;
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SignInManager<User> _signInManager;
    private readonly IUtilityTools _utilityTools;

    public UserHelper(DataContext context,
        UserManager<User> userManager,
        RoleManager<IdentityRole> roleManager,
        SignInManager<User> signInManager,
        IUtilityTools utilityTools)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _utilityTools = utilityTools;
    }

    // ============================================================
    // USERS
    // ============================================================

    public async Task<User> GetUserByUserNameAsync(string userName)
    {
        var user = await _userManager.FindByNameAsync(userName);
        return user!;
    }

    public async Task<User> GetUserByEmailAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        return user!;
    }


    public async Task<User> GetUserByIdAsync(Guid userId)
    {
        string id = userId.ToString();
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user!;
    }


    public async Task<IdentityResult> AddUserAsync(User user, string password)
    {
        var result = await _userManager.CreateAsync(user, password);
        return result;
    }

    public async Task<bool> DeleteUser(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        User? user = await _userManager.FindByNameAsync(username);
        if (user == null) return false;

        // 1. Buscar roles del usuario
        var roles = await _context.UserRoleDetails
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        // 2. Eliminarlos si existen
        if (roles.Any())
        {
            _context.UserRoleDetails.RemoveRange(roles);
            await _context.SaveChangesAsync();
        }

        // 3. Eliminar el usuario de Identity
        IdentityResult result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }

    public async Task<IdentityResult> UpdateUserAsync(User user)
    {
        return await _userManager.UpdateAsync(user);
    }

    // ============================================================
    // ROLES
    // ============================================================

    public async Task CheckRoleAsync(string roleName)
    {
        if (await _roleManager.RoleExistsAsync(roleName))
            return;

        IdentityResult result = await _roleManager.CreateAsync(new IdentityRole(roleName));
        if (!result.Succeeded)
        {
            string errors = string.Join(" | ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new ApplicationException($"No se pudo crear el rol '{roleName}': {errors}");
        }
    }

    public async Task AddUserToRoleAsync(User user, string roleName)
    {
        IdentityResult result = await _userManager.AddToRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            string errors = string.Join(" | ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new ApplicationException($"No se pudo asignar el rol '{roleName}' al usuario '{user.UserName}': {errors}");
        }
    }

    public async Task RemoveUserToRoleAsync(User user, string roleName)
        => await _userManager.RemoveFromRoleAsync(user, roleName);

    public async Task<bool> IsUserInRoleAsync(User user, string roleName)
        => await _userManager.IsInRoleAsync(user, roleName);

    // ============================================================
    // CLAIMS
    // ============================================================

    public async Task AddUserClaims(UserType userType, string userName)
    {
        var user = await _userManager.FindByNameAsync(userName);
        if (user != null)
            await _userManager.AddClaimAsync(user, new Claim(userType.ToString(), "1"));
    }

    public async Task RemoveUserClaims(UserType userType, string userName)
    {
        var user = await _userManager.FindByNameAsync(userName);
        if (user != null)
            await _userManager.RemoveClaimAsync(user, new Claim(userType.ToString(), "1"));
    }

    // ============================================================
    // LOGIN / LOGOUT
    // ============================================================

    public async Task<SignInResult> LoginAsync(LoginDTO model)
    {
        var user = await _userManager.FindByNameAsync(model.UserName);
        // ASP.NET Identity busca por NormalizedUserName y no distingue mayusculas de minusculas.
        // El sistema requiere que el nombre coincida exactamente con el valor almacenado.
        if (user == null
            || !string.Equals(user.UserName, model.UserName, StringComparison.Ordinal)
            || !user.Active)
        {
            return SignInResult.Failed;
        }

        return await _signInManager.PasswordSignInAsync(
            model.UserName,
            model.Password,
            isPersistent: false,
            lockoutOnFailure: true
        );
    }

    public async Task LogoutAsync()
        => await _signInManager.SignOutAsync();

    public async Task<SignInResult> ValidatePasswordAsync(User user, string password)
        => await _signInManager.CheckPasswordSignInAsync(user, password, false);

    // ============================================================
    // VERIFICACION EN DOS PASOS (Authenticator)
    // ============================================================

    //La clave secreta que comparten el servidor y la app del telefono. Identity la guarda
    //en AspNetUserTokens; la primera vez no existe y hay que pedirle que la cree.
    public async Task<string> GetAuthenticatorKeyAsync(User user)
    {
        string? clave = await _userManager.GetAuthenticatorKeyAsync(user);

        if (string.IsNullOrWhiteSpace(clave))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            clave = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        return clave ?? string.Empty;
    }

    //Los 6 digitos. La gente los copia con espacios o guiones.
    public async Task<bool> VerifyAuthenticatorCodeAsync(User user, string code)
    {
        string digitos = (code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);

        return await _userManager.VerifyTwoFactorTokenAsync(
            user, _userManager.Options.Tokens.AuthenticatorTokenProvider, digitos);
    }

    //Acepta el Authenticator o un codigo de respaldo (que se gasta al usarlo).
    //El codigo de respaldo de Identity es XXXXX-XXXXX: el guion hace parte del codigo.
    public async Task<bool> VerifyTwoFactorCodeAsync(User user, string code)
    {
        if (await VerifyAuthenticatorCodeAsync(user, code))
            return true;

        string respaldo = (code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty).ToUpperInvariant();

        if (respaldo.Length != 10)
            return false;

        IdentityResult resultado = await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, respaldo.Insert(5, "-"));
        return resultado.Succeeded;
    }

    //Al apagarla se descarta la clave: la proxima activacion genera un QR nuevo y la
    //entrada vieja de la app del telefono deja de servir.
    public async Task SetTwoFactorEnabledAsync(User user, bool enabled)
    {
        EnsureSucceeded(await _userManager.SetTwoFactorEnabledAsync(user, enabled));

        if (!enabled)
            EnsureSucceeded(await _userManager.ResetAuthenticatorKeyAsync(user));
    }

    //Identity no lanza excepcion al fallar: se lanza aqui para que la transaccion haga rollback
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded) return;

        throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }

    //Diez codigos de un solo uso. Generarlos BORRA los anteriores.
    public async Task<IEnumerable<string>> GenerateRecoveryCodesAsync(User user)
        => await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10) ?? Enumerable.Empty<string>();

    public async Task<int> CountRecoveryCodesAsync(User user)
        => await _userManager.CountRecoveryCodesAsync(user);

    //Un codigo equivocado cuenta como intento fallido, igual que una clave equivocada
    public async Task AccessFailedAsync(User user)
        => await _userManager.AccessFailedAsync(user);

    public async Task ResetAccessFailedAsync(User user)
        => await _userManager.ResetAccessFailedCountAsync(user);

    // ============================================================
    // PASSWORDS
    // ============================================================

    public async Task<IdentityResult> ChangePasswordAsync(User user, string oldPassword, string newPassword)
        => await _userManager.ChangePasswordAsync(user, oldPassword, newPassword);

    // ============================================================
    // EMAIL CONFIRMATION
    // ============================================================

    public async Task<string> GenerateEmailConfirmationTokenAsync(User user)
        => await _userManager.GenerateEmailConfirmationTokenAsync(user);

    public async Task<IdentityResult> ConfirmEmailAsync(User user, string token)
        => await _userManager.ConfirmEmailAsync(user, token);

    // ============================================================
    // PASSWORD RESET
    // ============================================================

    public async Task<string> GeneratePasswordResetTokenAsync(User user)
        => await _userManager.GeneratePasswordResetTokenAsync(user);

    public async Task<IdentityResult> ResetPasswordAsync(User user, string token, string password)
        => await _userManager.ResetPasswordAsync(user, token, password);

    // ============================================================
    // CUSTOM USER CREATION (TU L�GICA)
    // ============================================================

    public async Task<User> AddUserUsuarioAsync(string firstname, string lastname, string username,
            string email, string phone, string address, string job,
            int Idcorporate, string ImagenFull, string Origin, bool UserActivo, UserType usertype)
    {
        var clave = _utilityTools.GeneratePass(8);

        var user = new User
        {
            FirstName = firstname,
            LastName = lastname,
            Email = email,
            UserName = username,
            PhoneNumber = phone,
            CorporationId = Idcorporate,
            PhotoUser = ImagenFull,
            JobPosition = job,
            UserFrom = Origin,
            Active = UserActivo,
            UserRoleDetails = new List<UserRoleDetails>
            {
                new UserRoleDetails { UserType = usertype }
            },
            Pass = clave
        };

        var result = await _userManager.CreateAsync(user, clave);
        if (!result.Succeeded)
            return null!;

        var newUser = await GetUserByUserNameAsync(username);

        if (newUser != null)
        {
            await AddUserToRoleAsync(newUser, usertype.ToString());
            await AddUserClaims(usertype, username);
        }

        return newUser!;
    }

    public async Task<User> AddUserUsuarioSoftAsync(string firstname, string lastname, string username,
    string email, string phone, string address, string job,
    int Idcorporate, string ImagenFull, string Origin, bool UserActivo)
    {
        var clave = _utilityTools.GeneratePass(8);

        var user = new User
        {
            FirstName = firstname,
            LastName = lastname,
            Email = email,
            UserName = username,
            PhoneNumber = phone,
            CorporationId = Idcorporate,
            PhotoUser = ImagenFull,
            JobPosition = job,
            UserFrom = Origin,
            Active = UserActivo,
            Pass = clave
        };

        var result = await _userManager.CreateAsync(user, clave);
        if (!result.Succeeded)
            return null!;

        return await GetUserByUserNameAsync(username);
    }

}
