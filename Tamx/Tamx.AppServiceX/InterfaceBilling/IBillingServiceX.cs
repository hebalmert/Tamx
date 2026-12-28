using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceBilling;

public interface IBillingServiceX
{
    Task<ActionResponse<IEnumerable<SellListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<SellViewDTO>> GetAsync(Guid id, string username);

    Task<ActionResponse<byte[]>> GetPdfAsync(Guid id, int offsetMinutes, string username);
}
