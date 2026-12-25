namespace Tamx.DomainLogic.SettingModels;

public class JwtKeySetting
{
    public string? jwtKey { get; set; }

    // Vida corta del access token: se renueva solo con la cookie del refresh.
    public int ExpirationMinutes { get; set; } = 60;

    public int RefreshTokenExpirationDays { get; set; } = 1;
}
