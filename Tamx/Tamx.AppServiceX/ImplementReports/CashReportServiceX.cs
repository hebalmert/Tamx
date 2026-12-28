using Tamx.AppService.InterfacesReports;
using Tamx.AppServiceX.InterfaceReports;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementReports;

public class CashReportServiceX : ICashReportServiceX
{
    private readonly ICashReportService _service;

    public CashReportServiceX(ICashReportService service)
    {
        _service = service;
    }

    public Task<ActionResponse<CashReportDTO>> GetAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        return _service.GetAsync(dateStart, dateEnd, method, offsetMinutes, username);
    }

    public Task<ActionResponse<byte[]>> PdfAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        return _service.PdfAsync(dateStart, dateEnd, method, offsetMinutes, username);
    }

    public Task<ActionResponse<byte[]>> ExcelAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        return _service.ExcelAsync(dateStart, dateEnd, method, offsetMinutes, username);
    }

    public List<IntItemModel> Methods()
    {
        return _service.Methods();
    }
}
