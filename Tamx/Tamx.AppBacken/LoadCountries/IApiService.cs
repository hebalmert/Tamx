using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppBack.LoadCountries;

public interface IApiService
{
    Task<Response> GetListAsync<T>(string servicePrefix, string controller);
}