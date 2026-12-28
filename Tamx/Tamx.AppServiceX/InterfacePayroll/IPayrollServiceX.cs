using Tamx.Domain.EntitiesPayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfacePayroll;

public interface IPayrollServiceX
{
    Task<ActionResponse<IEnumerable<PayrollListDTO>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<PayrollViewDTO>> GetAsync(Guid id, string username);
    Task<ActionResponse<PayrollSettingDTO>> GetSettingAsync(string username);
    Task<ActionResponse<PayrollSettingDTO>> SaveSettingAsync(PayrollSettingDTO model, string username);
    Task<ActionResponse<PayrollPreviewDTO>> PreviewAsync(DateTime date, string username);
    Task<ActionResponse<PayrollPeriod>> GenerateAsync(PayrollGenerateDTO dto, string username);
    Task<ActionResponse<PayrollSummaryDTO>> GetSummaryAsync(string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
