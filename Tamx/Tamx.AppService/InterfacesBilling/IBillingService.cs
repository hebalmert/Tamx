using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesBilling;

public interface IBillingService
{
    Task<ActionResponse<IEnumerable<SellListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<SellViewDTO>> GetAsync(Guid id, string username);

    Task<ActionResponse<byte[]>> GetPdfAsync(Guid id, int offsetMinutes, string username);

    Task<ActionResponse<Sell>> CreateFromWorkOrderAsync(
        WorkOrder order,
        User user);
}
