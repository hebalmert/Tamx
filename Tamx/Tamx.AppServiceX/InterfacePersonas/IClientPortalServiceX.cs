using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IClientPortalServiceX
{
    Task<ActionResponse<IEnumerable<PortalImageDTO>>> GetDetailImagesAsync(
        Guid workOrderDetailId,
        WorkOrderImageType imageType,
        string username);

    Task<ActionResponse<IEnumerable<PortalBillDTO>>> GetBillsAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<PortalBillDTO>> GetBillAsync(Guid id, string username);

    Task<ActionResponse<ClientPortalSummaryDTO>> GetSummaryAsync(string username);

    Task<ActionResponse<IEnumerable<PortalOrderDTO>>> GetWorkOrdersAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<PortalOrderDetailDTO>> GetWorkOrderAsync(Guid id, string username);

    Task<ActionResponse<byte[]>> GetTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username);
}
