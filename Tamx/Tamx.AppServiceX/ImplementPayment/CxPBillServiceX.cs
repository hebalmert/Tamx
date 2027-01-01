using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppService.InterfacesPayment;
using Tamx.AppServiceX.InterfacePayment;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.ImplementPayment;

public class CxPBillServiceX : ICxPBillServiceX
{
    private readonly ICxPBillService _service;

    public CxPBillServiceX(ICxPBillService service)
    {
        _service = service;
    }

    public Task<ActionResponse<IEnumerable<CxPBill>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetAsync(pagination, username);
    }

    public Task<ActionResponse<CxPBill>> GetAsync(Guid id, string username)
    {
        return _service.GetAsync(id, username);
    }

    public Task<ActionResponse<CxPSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username)
    {
        return _service.GetSummaryAsync(offsetMinutes, username);
    }

    public Task<ActionResponse<CxPBill>> PayAsync(
        CxPBillPaymentDTO model,
        string username)
    {
        return _service.PayAsync(model, username);
    }

    public Task<ActionResponse<IEnumerable<TechBillDTO>>> GetMyAsync(
        PaginationDTO pagination,
        string username)
    {
        return _service.GetMyAsync(pagination, username);
    }

    public Task<ActionResponse<TechBillDTO>> GetMyAsync(Guid id, string username)
    {
        return _service.GetMyAsync(id, username);
    }

    public Task<ActionResponse<TechnicianPaymentSummaryDTO>> GetMySummaryAsync(
        string username)
    {
        return _service.GetMySummaryAsync(username);
    }

    public Task<ActionResponse<byte[]>> GetMyTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username)
    {
        return _service.GetMyTicketAsync(id, paymentId, offsetMinutes, username);
    }
}
