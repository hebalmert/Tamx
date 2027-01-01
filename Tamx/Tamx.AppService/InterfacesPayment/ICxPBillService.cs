using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppService.InterfacesPayment;

public interface ICxPBillService
{
    Task<ActionResponse<IEnumerable<CxPBill>>> GetAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<CxPBill>> GetAsync(
        Guid id,
        string username);

    Task<ActionResponse<CxPSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username);

    Task<ActionResponse<CxPBill>> PayAsync(
        CxPBillPaymentDTO model,
        string username);

    Task<ActionResponse<IEnumerable<TechBillDTO>>> GetMyAsync(
        PaginationDTO pagination,
        string username);

    Task<ActionResponse<TechBillDTO>> GetMyAsync(
        Guid id,
        string username);

    Task<ActionResponse<TechnicianPaymentSummaryDTO>> GetMySummaryAsync(
        string username);

    Task<ActionResponse<byte[]>> GetMyTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username);
}
