using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePayroll;
using Tamx.AppService.InterfacesEmails;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayroll;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xFiles.SignatureHelper;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementPayroll;

public class PayrollTicketService : IPayrollTicketService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IFileStorage _files;
    private readonly ImgSetting _settings;
    private readonly IPaymentTicketPdfService _pdf;
    private readonly IDocumentMailService _mail;

    public PayrollTicketService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IFileStorage files,
        IOptions<ImgSetting> settings,
        IPaymentTicketPdfService pdf,
        IDocumentMailService mail)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _files = files;
        _settings = settings.Value;
        _pdf = pdf;
        _mail = mail;
    }

    public async Task<ActionResponse<byte[]>> GetAsync(Guid payrollDetailId, int offsetMinutes, string username)
    {
        try
        {
            PayrollDetail? detail = await FindAsync(payrollDetailId, username);
            if (detail == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            string fileName = FileName(payrollDetailId);

            //Un solo archivo por pago
            byte[]? stored = await ReadAsync(fileName, _settings.NominaTicket);
            if (stored != null) return Success(stored);

            byte[] pdf = await BuildAsync(detail, offsetMinutes);
            await SaveAsync(fileName, pdf);

            return Success(pdf);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<byte[]>(exception);
        }
    }

    public async Task<ActionResponse<bool>> SendAsync(Guid payrollDetailId, int offsetMinutes, string username)
    {
        try
        {
            ActionResponse<byte[]> ticket = await GetAsync(payrollDetailId, offsetMinutes, username);
            if (!ticket.WasSuccess) return Fail<bool>(ticket.Message!);

            PayrollDetail detail = (await FindAsync(payrollDetailId, username))!;

            ActionResponse<bool> sent = await _mail.SendPdfAsync(detail.CorporationId, detail.Employee?.Email, detail.EmployeeName,
                _localizer[nameof(Resource.Ticket_PayrollTitle)], _localizer[nameof(Resource.Mail_TechTicketMessage)],
                "nomina.pdf", ticket.Result!);

            if (sent.WasSuccess) await MarkSentAsync(payrollDetailId);

            return sent;
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task RemoveAsync(List<Guid> payrollDetailIds)
    {
        foreach (Guid id in payrollDetailIds)
        {
            try
            {
                await _files.RemoveFileAsync(_settings.NominaTicket, FileName(id));
            }
            catch (Exception exception)
            {
                //La nomina ya se borro; solo se registra el error
                await _errors.HandleErrorAsync<bool>(exception);
            }
        }
    }

    private async Task MarkSentAsync(Guid payrollDetailId)
    {
        try
        {
            await _context.PayrollDetails
                .Where(item => item.PayrollDetailId == payrollDetailId)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.TicketSentDate, DateTime.UtcNow));
        }
        catch (Exception exception)
        {
            //El correo ya salio; solo se registra el error
            await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private static string FileName(Guid payrollDetailId) => $"{payrollDetailId}.pdf";

    private async Task<PayrollDetail?> FindAsync(Guid payrollDetailId, string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        if (user?.CorporationId == null) return null;

        return await _context.PayrollDetails
            .AsNoTracking()
            .Include(item => item.Employee)
            .Include(item => item.PayrollPeriod)
            .FirstOrDefaultAsync(item => item.PayrollDetailId == payrollDetailId && item.CorporationId == user.CorporationId);
    }

    private async Task<byte[]> BuildAsync(PayrollDetail detail, int offsetMinutes)
    {
        var corporation = await _context.Corporations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.CorporationId == detail.CorporationId);

        PayrollPeriod period = detail.PayrollPeriod!;
        byte[]? logo = string.IsNullOrWhiteSpace(corporation?.Imagen)
            ? null
            : await ReadAsync(corporation.Imagen, _settings.ImgCorporation);

        return _pdf.Create(new PaymentTicketDTO
        {
            CorporationName = corporation?.Name ?? string.Empty,
            CorporationDocument = corporation?.NroDocument,
            CorporationAddress = corporation?.Address,
            CorporationPhone = string.Join(" - ", new[] { corporation?.Phone, corporation?.Phone2 }.Where(phone => !string.IsNullOrWhiteSpace(phone))),
            Logo = logo,
            Title = _localizer[nameof(Resource.Ticket_PayrollTitle)],
            Number = period.PeriodName,
            Date = period.DateCreated.AddMinutes(offsetMinutes),
            Rows =
            [
                new() { Label = _localizer[nameof(Resource.Payroll_Employee)], Value = detail.EmployeeName },
                new() { Label = _localizer[nameof(Resource.Document)], Value = detail.Employee?.Document },
                new() { Label = _localizer[nameof(Resource.Employee_Position)], Value = detail.Position },
                new() { Label = _localizer[nameof(Resource.Payroll_StartDate)], Value = period.StartDate.ToString("d") },
                new() { Label = _localizer[nameof(Resource.Payroll_EndDate)], Value = period.EndDate.ToString("d") }
            ],
            Payments = [new PaymentTicketLineDTO { Label = _localizer[nameof(Resource.Payroll_Amount)], Amount = detail.Amount }],
            HideBalances = true,
            SignatureLabel = _localizer[nameof(Resource.Ticket_EmployeeSignature)]
        });
    }

    private async Task SaveAsync(string fileName, byte[] pdf)
    {
        try
        {
            await _files.SaveFileAsync(pdf, fileName, _settings.NominaTicket, fileName, "application/pdf");
        }
        catch (Exception exception)
        {
            await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private async Task<byte[]?> ReadAsync(string fileName, string container)
    {
        try
        {
            var file = await _files.GetFileBase64Async(fileName, container);
            string? data = file?.Base64;

            return string.IsNullOrWhiteSpace(data) ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
