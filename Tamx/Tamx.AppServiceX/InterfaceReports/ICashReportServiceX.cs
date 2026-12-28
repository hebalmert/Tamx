using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceReports;

public interface ICashReportServiceX
{
    Task<ActionResponse<CashReportDTO>> GetAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username);

    Task<ActionResponse<byte[]>> PdfAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username);

    Task<ActionResponse<byte[]>> ExcelAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username);

    List<IntItemModel> Methods();
}
