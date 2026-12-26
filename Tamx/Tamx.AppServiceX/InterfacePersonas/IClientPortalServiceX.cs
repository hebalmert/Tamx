using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePersonas;

public interface IClientPortalServiceX
{
    Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetDetailImagesAsync(
        Guid workOrderDetailId,
        WorkOrderImageType imageType,
        string username);

    Task<ActionResponse<IEnumerable<CxCBill>>> GetBillsAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<CxCBill>> GetBillAsync(Guid id, string username);

    Task<ActionResponse<ClientPortalSummaryDTO>> GetSummaryAsync(string username);

    Task<ActionResponse<IEnumerable<WorkOrder>>> GetWorkOrdersAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<WorkOrder>> GetWorkOrderAsync(Guid id, string username);
}
