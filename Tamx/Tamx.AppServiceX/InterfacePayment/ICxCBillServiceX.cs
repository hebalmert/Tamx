using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayment;

public interface ICxCBillServiceX
{
    Task<ActionResponse<IEnumerable<CxCBillListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<CxCSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username);

    Task<ActionResponse<CxCBill>> GetAsync(Guid id, string username);

    Task<ActionResponse<CxCBill>> PayAsync(
        CxCBillPaymentDTO model,
        string username);

    Task<ActionResponse<CxCBill>> CancelAsync(
        CxCBillCancelDTO model,
        string username);
}
