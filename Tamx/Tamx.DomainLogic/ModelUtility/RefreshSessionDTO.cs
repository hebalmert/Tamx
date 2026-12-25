using Tamx.DomainLogic.AppResponses;

namespace Tamx.DomainLogic.ModelUtility;

public class RefreshSessionDTO
{
    public TokenDTO AccessToken { get; set; } = new();

    public string RefreshToken { get; set; } = string.Empty;
}
