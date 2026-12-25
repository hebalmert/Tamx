using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using Tamx.AppFront.Helper;
using Tamx.DomainLogic.AppResponses;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;

namespace Tamx.AppFront.AuthenticationProviders
{
    public class AuthenticationProviderJWT : AuthenticationStateProvider, ILoginService
    {
        private const string LegacyTokenKey = "TOKEN_KEY";

        private readonly ILocalStorageService _localStorage;
        private readonly HttpClient _httpClient;
        private readonly ISessionServiceModel<SessionModelDTO> _sessionModel;
        private readonly AuthenticationState _anonimous;

        //El access token vive SOLO en memoria: nunca toca el LocalStorage
        private string? _token;

        //La renovacion que esta en marcha, para que no se pidan varias a la vez
        private Task? _refreshInFlight;

        public AuthenticationProviderJWT(ILocalStorageService localStorage, HttpClient httpClient,
            ISessionServiceModel<SessionModelDTO> SessionModel)
        {
            _localStorage = localStorage;
            _httpClient = httpClient;
            _sessionModel = SessionModel;
            _anonimous = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            //Limpieza del esquema viejo, cuando el token se guardaba en el navegador
            await _localStorage.RemoveItemAsync(LegacyTokenKey);

            //Al recargar la pagina el token de memoria se perdio: se recupera con la cookie del refresh
            if (!IsValid(_token))
            {
                await RefreshOnceAsync();
            }

            return IsValid(_token) ? BuildAuthenticationState(_token!) : _anonimous;
        }

        public async Task<string?> GetAccessTokenAsync()
        {
            //Si al token le quedan menos de 30 segundos se renueva ya: entregarlo asi
            //hace que la peticion salga y llegue vencida. Solo cuando HAY token, para no
            //sumarle una llamada de mas a cada peticion publica.
            if (_token is not null && !IsValid(_token, TimeSpan.FromSeconds(30)))
            {
                await RefreshOnceAsync();
            }

            return IsValid(_token) ? _token : null;
        }

        public async Task LoginAsync(string token)
        {
            _token = token;

            //El reloj de inactividad arranca CON la sesion. Sin esto, IdleLogout lee el
            //lastActivity de la sesion anterior, lo ve vencido y cierra la sesion recien
            //creada: el login rebotaba al primer intento y pasaba al segundo.
            //Queda simetrico con LogoutAsync, que lo borra. Se guarda en UTC,
            //igual que lo compara IdleLogout.
            await _localStorage.SetItemAsync("lastActivity", DateTime.UtcNow.ToString("o"));

            NotifyAuthenticationStateChanged(Task.FromResult(BuildAuthenticationState(token)));
        }

        public async Task LogoutAsync()
        {
            //El servidor anula el refresh token y borra la cookie
            try
            {
                await _httpClient.PostAsync("api/v1/accounts/Logout", null);
            }
            catch
            {
                //Un fallo de red no debe impedir el cierre de sesion local
            }

            _token = null;

            await _sessionModel.ClearSessionAsync("SessionDTO");
            await _localStorage.RemoveItemAsync("lastActivity");

            _httpClient.DefaultRequestHeaders.Authorization = null;
            NotifyAuthenticationStateChanged(Task.FromResult(_anonimous));
        }

        // Al recargar (F5) varios componentes piden el estado de sesion A LA VEZ: el Router,
        // el layout, IdleLogout... Si cada uno llamaba por su cuenta a RefreshToken, como el
        // Backend ROTA el token en cada renovacion, la primera llamada invalidaba el que las
        // otras llevaban: esas fallaban y el usuario quedaba como anonimo. De ahi el "Access
        // restricted" al dar F5 estando dentro, y que a veces pasara y a veces no.
        //
        // Ahora todos esperan la MISMA renovacion. Es el mismo arreglo que ya lleva Spix.
        private async Task RefreshOnceAsync()
        {
            _refreshInFlight ??= RefreshAsync();

            try
            {
                await _refreshInFlight;
            }
            finally
            {
                _refreshInFlight = null;
            }
        }

        private async Task RefreshAsync()
        {
            try
            {
                var response = await _httpClient.PostAsync("api/v1/accounts/RefreshToken", null);
                if (!response.IsSuccessStatusCode)
                {
                    return;
                }

                TokenDTO? value = await response.Content.ReadFromJsonAsync<TokenDTO>();
                if (value is not null && IsValid(value.Token))
                {
                    _token = value.Token;
                }
            }
            catch
            {
                //Sin cookie valida la sesion queda anonima
            }
        }

        private AuthenticationState BuildAuthenticationState(string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var claims = ParseClaimsFromJWT(token);

            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt")));
        }

        private IEnumerable<Claim> ParseClaimsFromJWT(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            return jwt.Claims;
        }

        //El margen sirve para renovar ANTES de que venza: un token que caduca dentro de
        //un segundo ya no vale para la peticion que se esta armando.
        private static bool IsValid(string? token, TimeSpan margen = default)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            try
            {
                return new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo > DateTime.UtcNow.Add(margen);
            }
            catch
            {
                return false;
            }
        }
    }
}
