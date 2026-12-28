using Tamx.DomainLogic.EntitiesSoftDTO;

namespace Tamx.xFiles.ReportHelper;

public interface ICashReportExportService
{
    byte[] Pdf(CashReportDTO model);

    byte[] Excel(CashReportDTO model);
}
