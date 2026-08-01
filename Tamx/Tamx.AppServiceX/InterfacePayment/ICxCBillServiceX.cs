using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayment;

public interface ICxCBillServiceX
{
    Task<ActionResponse<IEnumerable<CxCBill>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<CxCBill>> GetAsync(Guid id, string username);

    Task<ActionResponse<CxCBill>> PayAsync(
        CxCBillPaymentDTO model,
        string username);

    Task<ActionResponse<CxCBill>> CancelAsync(
        CxCBillCancelDTO model,
        string username);
}
