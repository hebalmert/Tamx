using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesReports;
using Tamx.Domain.Entities;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xFiles.ReportHelper;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementReports;

//Caja: lo que entra de clientes y lo que sale a tecnicos y nomina
public class CashReportService : ICashReportService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enums;
    private readonly ICashReportExportService _export;

    public CashReportService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IEnumMultilLanguageService enums,
        ICashReportExportService export)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _enums = enums;
        _export = export;
    }

    public List<IntItemModel> Methods()
    {
        return _enums.GetEnumSelectList<PaymentMethod>(nameof(Resource.CashReport_AllMethods))
            .Where(item => item.Value == 0 || Enum.IsDefined((PaymentMethod)item.Value))
            .ToList();
    }

    public async Task<ActionResponse<CashReportDTO>> GetAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        try
        {
            User? user = await _users.GetUserByUserNameAsync(username);

            if (user?.CorporationId == null)
                return Fail<CashReportDTO>(nameof(Resource.Generic_AuthIdFail));

            if (!TryDate(dateStart, out DateTime from) || !TryDate(dateEnd, out DateTime to) || to < from)
                return Fail<CashReportDTO>(nameof(Resource.CashReport_WrongDates));

            int corporationId = user.CorporationId.Value;

            //Las fechas se guardan en UTC
            DateTime start = from.AddMinutes(-offsetMinutes);
            DateTime end = to.AddDays(1).AddMinutes(-offsetMinutes);

            List<CashLineDTO> lines =
            [
                .. await IncomeAsync(corporationId, start, end),
                .. await DepositsAsync(corporationId, start, end),
                .. await TechniciansAsync(corporationId, start, end),
                .. await PayrollAsync(corporationId, start, end)
            ];

            if (method != 0)
            {
                lines = lines.Where(line => line.Method == method).ToList();
            }

            foreach (CashLineDTO line in lines)
            {
                line.Date = line.Date.AddMinutes(offsetMinutes);
                line.KindName = _localizer[$"CashReport_Kind_{line.Kind}"];
                line.MethodName = Enum.IsDefined((PaymentMethod)line.Method)
                    ? _enums.GetLocalizedName((PaymentMethod)line.Method)
                    : _localizer[nameof(Resource.CashReport_NoMethod)];
            }

            var report = new CashReportDTO
            {
                CorporationName = await _context.Corporations
                    .Where(item => item.CorporationId == corporationId)
                    .Select(item => item.Name)
                    .FirstOrDefaultAsync() ?? string.Empty,
                From = from,
                To = to,
                MoneyIn = lines.Where(line => line.Amount > 0).Sum(line => line.Amount),
                MoneyOut = -lines.Where(line => line.Amount < 0).Sum(line => line.Amount),
                Balance = lines.Sum(line => line.Amount),
                Lines = lines.OrderBy(line => line.Date).ToList(),
                Methods = Enum.GetValues<PaymentMethod>()
                    .Where(item => Enum.IsDefined(item) && (int)item != 0)
                    .Select(item => new CashMethodDTO
                    {
                        Name = _enums.GetLocalizedName(item),
                        Balance = lines.Where(line => line.Method == (int)item).Sum(line => line.Amount)
                    })
                    .ToList()
            };

            decimal withoutMethod = lines.Where(line => !Enum.IsDefined((PaymentMethod)line.Method)).Sum(line => line.Amount);
            if (withoutMethod != 0)
            {
                report.Methods.Add(new CashMethodDTO { Name = _localizer[nameof(Resource.CashReport_NoMethod)], Balance = withoutMethod });
            }

            return new ActionResponse<CashReportDTO> { WasSuccess = true, Result = report };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CashReportDTO>(exception);
        }
    }

    public Task<ActionResponse<byte[]>> PdfAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        return ExportAsync(_export.Pdf, dateStart, dateEnd, method, offsetMinutes, username);
    }

    public Task<ActionResponse<byte[]>> ExcelAsync(string? dateStart, string? dateEnd, int method, int offsetMinutes, string username)
    {
        return ExportAsync(_export.Excel, dateStart, dateEnd, method, offsetMinutes, username);
    }

    private async Task<ActionResponse<byte[]>> ExportAsync(
        Func<CashReportDTO, byte[]> build,
        string? dateStart,
        string? dateEnd,
        int method,
        int offsetMinutes,
        string username)
    {
        try
        {
            ActionResponse<CashReportDTO> report = await GetAsync(dateStart, dateEnd, method, offsetMinutes, username);
            if (!report.WasSuccess) return new ActionResponse<byte[]> { WasSuccess = false, Message = report.Message };

            return new ActionResponse<byte[]> { WasSuccess = true, Result = build(report.Result!) };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<byte[]>(exception);
        }
    }

    //Cobros a clientes (al facturar y abonos a la cuenta)
    private Task<List<CashLineDTO>> IncomeAsync(int corporationId, DateTime start, DateTime end)
    {
        return _context.CxCBillDetails
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId
                        && item.DateCreated >= start
                        && item.DateCreated < end
                        && item.PaymentAmount > 0
                        && !item.CxCBill!.Cancelled)
            .Select(item => new CashLineDTO
            {
                Date = item.DateCreated,
                Kind = CashMovementKind.Income,
                Who = item.CxCBill!.ClientName,
                Detail = (item.PaymentNumber ?? item.CxCBill.CollectionNumber ?? "") + " - " + (item.CxCBill.Sell!.InvoiceNumber ?? ""),
                Method = (int)item.PaymentMethod,
                RegisteredBy = item.RegisteredByName,
                Amount = item.PaymentAmount
            })
            .ToListAsync();
    }

    //Abonos de ordenes que todavia no se han facturado (al facturar pasan a la cuenta)
    private Task<List<CashLineDTO>> DepositsAsync(int corporationId, DateTime start, DateTime end)
    {
        return _context.WorkOrderPayments
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId
                        && item.DateCreated >= start
                        && item.DateCreated < end
                        && !_context.Sells.Any(sell => sell.WorkOrderId == item.WorkOrderId && !sell.Cancelled))
            .Select(item => new CashLineDTO
            {
                Date = item.DateCreated,
                Kind = CashMovementKind.Deposit,
                Who = item.WorkOrder!.Client!.FirstName + " " + item.WorkOrder.Client.LastName,
                Detail = "#" + item.WorkOrder.WorkOrderNumber,
                Method = (int)item.PaymentMethod,
                RegisteredBy = item.RegisteredByName,
                Amount = item.Amount
            })
            .ToListAsync();
    }

    private Task<List<CashLineDTO>> TechniciansAsync(int corporationId, DateTime start, DateTime end)
    {
        return _context.CxPBillDetails
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId
                        && item.DateCreated >= start
                        && item.DateCreated < end
                        && item.PaymentAmount > 0)
            .Select(item => new CashLineDTO
            {
                Date = item.DateCreated,
                Kind = CashMovementKind.Technician,
                Who = item.CxPBill!.TechnicianName,
                Detail = "#" + item.CxPBill.WorkOrderNumber + " - " + item.CxPBill.ServiceName,
                Method = (int)item.PaymentMethod,
                RegisteredBy = item.RegisteredByName,
                Amount = -item.PaymentAmount
            })
            .ToListAsync();
    }

    private Task<List<CashLineDTO>> PayrollAsync(int corporationId, DateTime start, DateTime end)
    {
        return _context.PayrollDetails
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId
                        && item.PayrollPeriod!.DateCreated >= start
                        && item.PayrollPeriod.DateCreated < end)
            .Select(item => new CashLineDTO
            {
                Date = item.PayrollPeriod!.DateCreated,
                Kind = CashMovementKind.Payroll,
                Who = item.EmployeeName,
                Detail = item.PayrollPeriod.PeriodName,
                Method = (int)item.PayrollPeriod.PaymentMethod,
                Amount = -item.Amount
            })
            .ToListAsync();
    }

    private static bool TryDate(string? value, out DateTime date)
    {
        return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
}
