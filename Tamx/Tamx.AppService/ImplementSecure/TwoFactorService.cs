using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using QRCoder;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesSecure;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.AppResponses;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;
using System.Text;

namespace Tamx.Services.ImplementSecure;

//La verificacion en dos pasos con una app de Authenticator (Google, Microsoft, Authy...).
//
//No hay servicio externo ni cuenta que crear: el telefono y el servidor comparten una
//clave secreta y los dos calculan el mismo numero de 6 digitos a partir de la hora. Por
//eso funciona sin internet del lado del telefono.
//
//Identity ya guarda todo lo que hace falta (la clave en AspNetUserTokens, la bandera en
//AspNetUsers), asi que este servicio no tiene tabla propia ni migracion.
public class TwoFactorService : ITwoFactorService
{
    //Lo que el usuario ve en su Authenticator junto al numero
    private const string Emisor = "Tamx";

    private readonly DataContext _context;
    private readonly IUserHelper _userHelper;
    private readonly HttpErrorHandler _httpErrorHandler;
    private readonly IStringLocalizer _localizer;
    private readonly ITransactionManager _transaction;

    public TwoFactorService(
        DataContext context,
        IUserHelper userHelper,
        HttpErrorHandler httpErrorHandler,
        IStringLocalizer localizer,
        ITransactionManager transaction)
    {
        _context = context;
        _userHelper = userHelper;
        _httpErrorHandler = httpErrorHandler;
        _localizer = localizer;
        _transaction = transaction;
    }

    public async Task<ActionResponse<TwoFactorStatusDTO>> GetStatusAsync(string username)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
                return AuthFail<TwoFactorStatusDTO>();

            var estado = new TwoFactorStatusDTO
            {
                Enabled = user.TwoFactorEnabled,
                RecoveryCodesLeft = user.TwoFactorEnabled
                    ? await _userHelper.CountRecoveryCodesAsync(user)
                    : 0
            };

            return Success(estado);
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<TwoFactorStatusDTO>(ex);
        }
    }

    public async Task<ActionResponse<TwoFactorSetupDTO>> GetSetupAsync(string username)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
                return AuthFail<TwoFactorSetupDTO>();

            if (user.TwoFactorEnabled)
                return Fail<TwoFactorSetupDTO>(nameof(Resource.TwoFa_AlreadyEnabled));

            string clave = await _userHelper.GetAuthenticatorKeyAsync(user);
            string etiqueta = await ArmarEtiquetaAsync(user);

            var setup = new TwoFactorSetupDTO
            {
                ManualKey = EnBloques(clave),
                QrBase64 = DibujarQr(ArmarUri(etiqueta, clave))
            };

            return Success(setup);
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<TwoFactorSetupDTO>(ex);
        }
    }

    public async Task<ActionResponse<List<string>>> EnableAsync(string username, string code)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
                return AuthFail<List<string>>();

            if (user.TwoFactorEnabled)
                return Fail<List<string>>(nameof(Resource.TwoFa_AlreadyEnabled));

            //El primer codigo prueba que el telefono quedo bien enrolado. Si no se pidiera,
            //se podria activar con un QR que nadie escaneo y el usuario quedaria afuera.
            if (!await _userHelper.VerifyAuthenticatorCodeAsync(user, Limpiar(code)))
                return Fail<List<string>>(nameof(Resource.TwoFa_CodeInvalid));

            await _transaction.BeginTransactionAsync();
            await _userHelper.SetTwoFactorEnabledAsync(user, true);

            var codigos = (await _userHelper.GenerateRecoveryCodesAsync(user)).ToList();
            if (codigos.Count == 0)
            {
                //Sin codigos de respaldo no se activa
                await _transaction.RollbackTransactionAsync();
                return Fail<List<string>>(nameof(Resource.Generic_UnexpectedError));
            }

            await _transaction.CommitTransactionAsync();

            return Success(codigos);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<List<string>>(ex);
        }
    }

    public async Task<ActionResponse<bool>> DisableAsync(string username, string code)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
                return AuthFail<bool>();

            if (!user.TwoFactorEnabled)
                return Fail<bool>(nameof(Resource.TwoFa_NotEnabled));

            //Un codigo de respaldo se consume al verificarlo: va dentro de la transaccion
            await _transaction.BeginTransactionAsync();

            if (!await _userHelper.VerifyTwoFactorCodeAsync(user, code))
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<bool>(nameof(Resource.TwoFa_CodeInvalid));
            }

            await _userHelper.SetTwoFactorEnabledAsync(user, false);
            await _transaction.CommitTransactionAsync();

            return Success(true);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex);
        }
    }

    public async Task<ActionResponse<List<string>>> ResetRecoveryCodesAsync(string username, string code)
    {
        try
        {
            var user = await _userHelper.GetUserByUserNameAsync(username);
            if (user == null)
                return AuthFail<List<string>>();

            if (!user.TwoFactorEnabled)
                return Fail<List<string>>(nameof(Resource.TwoFa_NotEnabled));

            //Aqui solo vale el Authenticator: con un codigo de respaldo se podrian renovar
            //los demas y eso convierte un papel perdido en una llave permanente.
            if (!await _userHelper.VerifyAuthenticatorCodeAsync(user, Limpiar(code)))
                return Fail<List<string>>(nameof(Resource.TwoFa_CodeInvalid));

            var codigos = await _userHelper.GenerateRecoveryCodesAsync(user);

            return Success(codigos.ToList());
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<List<string>>(ex);
        }
    }

    public async Task<ActionResponse<bool>> DisableForUserAsync(string targetUserName, string adminUserName)
    {
        try
        {
            var admin = await _userHelper.GetUserByUserNameAsync(adminUserName);
            if (admin == null)
                return AuthFail<bool>();

            var user = await _userHelper.GetUserByUserNameAsync(targetUserName);
            if (user == null)
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

            //El administrador de una empresa solo manda sobre su propia gente. El Admin del
            //SaaS no tiene corporacion y puede sobre todos.
            if (admin.CorporationId > 0 && user.CorporationId != admin.CorporationId)
                return AuthFail<bool>();

            await _transaction.BeginTransactionAsync();
            await _userHelper.SetTwoFactorEnabledAsync(user, false);
            await _transaction.CommitTransactionAsync();

            return Success(true);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex);
        }
    }

    // ============================================================
    // Apoyo
    // ============================================================

    //Lo que se lee en el telefono: "Tamx (Mi Empresa)" y debajo el usuario
    private async Task<string> ArmarEtiquetaAsync(User user)
    {
        if (user.CorporationId is null or 0)
            return Emisor;

        string? nombre = await _context.Corporations
            .AsNoTracking()
            .Where(x => x.CorporationId == user.CorporationId)
            .Select(x => x.Name)
            .FirstOrDefaultAsync();

        return string.IsNullOrWhiteSpace(nombre) ? Emisor : $"{Emisor} ({nombre})";
    }

    //El formato que entienden todas las apps de Authenticator
    private static string ArmarUri(string etiqueta, string clave)
    {
        string emisor = Uri.EscapeDataString(etiqueta);

        return $"otpauth://totp/{emisor}?secret={clave}&issuer={emisor}&digits=6&period=30";
    }

    //PNG en base64, listo para un <img src="data:image/png;base64,...">
    private static string DibujarQr(string uri)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);

        var png = new PngByteQRCode(datos);

        return Convert.ToBase64String(png.GetGraphic(8));
    }

    //La clave de corrido es imposible de teclear sin equivocarse: se parte de cuatro en cuatro
    private static string EnBloques(string clave)
    {
        var texto = new StringBuilder();

        for (int i = 0; i < clave.Length; i += 4)
        {
            if (i > 0)
            {
                texto.Append(' ');
            }

            texto.Append(clave.AsSpan(i, Math.Min(4, clave.Length - i)));
        }

        return texto.ToString();
    }

    //La gente copia el codigo con espacios o guiones; el telefono tampoco es consistente
    private static string Limpiar(string? code) =>
        (code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty).Trim();

    private ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };

    private ActionResponse<T> Fail<T>(string resourceKey) => new()
    {
        WasSuccess = false,
        Message = _localizer[resourceKey]
    };

    private ActionResponse<T> AuthFail<T>() => new()
    {
        WasSuccess = false,
        Message = _localizer[nameof(Resource.Generic_AuthIdFail)]
    };
}
