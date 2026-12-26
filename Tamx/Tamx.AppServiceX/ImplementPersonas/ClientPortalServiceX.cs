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

    public Task<ActionResponse<IEnumerable<CxCBill>>> GetBillsAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetBillsAsync(pagination, username);
    }

    public Task<ActionResponse<CxCBill>> GetBillAsync(Guid id, string username)
    {
        return _service.GetBillAsync(id, username);
    }

    public Task<ActionResponse<ClientPortalSummaryDTO>> GetSummaryAsync(string username)
    {
        return _service.GetSummaryAsync(username);
    }

    public Task<ActionResponse<IEnumerable<WorkOrder>>> GetWorkOrdersAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetWorkOrdersAsync(pagination, username);
    }

    public Task<ActionResponse<WorkOrder>> GetWorkOrderAsync(Guid id, string username)
    {
        return _service.GetWorkOrderAsync(id, username);
    }

    public Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetDetailImagesAsync(
        Guid workOrderDetailId,
        WorkOrderImageType imageType,
        string username)
    {
        return _service.GetDetailImagesAsync(workOrderDetailId, imageType, username);
    }
}
