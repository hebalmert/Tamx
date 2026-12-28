using Tamx.AppService.InterfacesPayment;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPayment;

public class CxCBillServiceX : ICxCBillServiceX
{
    private readonly ICxCBillService _service;

    public CxCBillServiceX(ICxCBillService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<CxCBillListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<CxCSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username)
    {
        return _service.GetSummaryAsync(offsetMinutes, username);
    }

    public Task<ActionResponse<CxCBill>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<CxCBill>> PayAsync(
        CxCBillPaymentDTO model,
        string username)
    {
        return _service.PayAsync(model, username);
    }

    public Task<ActionResponse<CxCBill>> CancelAsync(
        CxCBillCancelDTO model,
        string username)
    {
        return _service.CancelAsync(model, username);
    }
}
