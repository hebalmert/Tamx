using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppService.InterfacePersonas;
using Tamx.AppServiceX.InterfacePersonas;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPersonas;

public class ClientPortalServiceX : IClientPortalServiceX
{
    private readonly IClientPortalService _service;

    public ClientPortalServiceX(IClientPortalService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<PortalBillDTO>>> GetBillsAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetBillsAsync(pagination, username);
    }

    public Task<ActionResponse<PortalBillDTO>> GetBillAsync(Guid id, string username)
    {
        return _service.GetBillAsync(id, username);
    }

    public Task<ActionResponse<ClientPortalSummaryDTO>> GetSummaryAsync(string username)
    {
        return _service.GetSummaryAsync(username);
    }

    public Task<ActionResponse<IEnumerable<PortalOrderDTO>>> GetWorkOrdersAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetWorkOrdersAsync(pagination, username);
    }

    public Task<ActionResponse<PortalOrderDetailDTO>> GetWorkOrderAsync(Guid id, string username)
    {
        return _service.GetWorkOrderAsync(id, username);
    }

    public Task<ActionResponse<IEnumerable<PortalImageDTO>>> GetDetailImagesAsync(
        Guid workOrderDetailId,
        WorkOrderImageType imageType,
        string username)
    {
        return _service.GetDetailImagesAsync(workOrderDetailId, imageType, username);
    }

    public Task<ActionResponse<byte[]>> GetTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username)
    {
        return _service.GetTicketAsync(id, paymentId, offsetMinutes, username);
    }
}
