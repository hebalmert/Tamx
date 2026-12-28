using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Tamx.AppInfra;
using Tamx.AppInfra.EnumMultilLanguage;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEmails;
using Tamx.AppService.InterfacesPayment;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xFiles.SignatureHelper;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementPayment;

public class CxPTicketService : ICxPTicketService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IEnumMultilLanguageService _enums;
    private readonly IFileStorage _files;
    private readonly ImgSetting _settings;
    private readonly IPaymentTicketPdfService _pdf;
    private readonly IDocumentMailService _mail;

    public CxPTicketService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IEnumMultilLanguageService enums,
        IFileStorage files,
        IOptions<ImgSetting> settings,
        IPaymentTicketPdfService pdf,
        IDocumentMailService mail)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _enums = enums;
        _files = files;
        _settings = settings.Value;
        _pdf = pdf;
        _mail = mail;
    }

    public async Task<ActionResponse<byte[]>> GetAsync(Guid cxpBillId, Guid? paymentId, int offsetMinutes, string username)
    {
        try
        {
            CxPBill? bill = await FindAsync(cxpBillId, username);
            if (bill == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_IdNotFound)]);
            if ((bill.CxPBillDetails?.Count ?? 0) == 0) return Fail<byte[]>(_localizer[nameof(Resource.Ticket_NoPayments)]);

            bool isFinal = paymentId == null && bill.Paid;

            //El recibo final es un solo archivo por cuenta
            if (isFinal)
            {
                byte[]? stored = await ReadAsync(FileName(bill));
                if (stored != null) return Success(stored);
            }

            byte[]? pdf = await BuildAsync(bill, paymentId, offsetMinutes);
            if (pdf == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_IdNotFound)]);

            if (isFinal) await SaveAsync(FileName(bill), pdf);

            return Success(pdf);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<byte[]>(exception);
        }
    }

    public async Task<ActionResponse<bool>> SendAsync(Guid cxpBillId, int offsetMinutes, string username)
    {
        try
        {
            ActionResponse<byte[]> ticket = await GetAsync(cxpBillId, null, offsetMinutes, username);
            if (!ticket.WasSuccess) return Fail<bool>(ticket.Message!);

            CxPBill bill = (await FindAsync(cxpBillId, username))!;
            string? email = bill.Technician?.Email;

            return await _mail.SendPdfAsync(bill.CorporationId, email, bill.TechnicianName,
                _localizer[nameof(Resource.Ticket_TechTitle)], _localizer[nameof(Resource.Mail_TechTicketMessage)],
                $"pago-{bill.PaymentOrderNumber}.pdf", ticket.Result!);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task StoreAsync(Guid cxpBillId, int offsetMinutes, string username)
    {
        try
        {
            CxPBill? bill = await FindAsync(cxpBillId, username);
            if (bill == null || !bill.Paid) return;

            byte[]? pdf = await BuildAsync(bill, null, offsetMinutes);
            if (pdf != null) await SaveAsync(FileName(bill), pdf);
        }
        catch (Exception exception)
        {
            //Se registra el error; el recibo se vuelve a generar al imprimirlo
            await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private static string FileName(CxPBill bill) => $"{bill.CxPBillId}.pdf";

    private async Task SaveAsync(string fileName, byte[] pdf)
    {
        try
        {
            await _files.SaveFileAsync(pdf, fileName, _settings.CuentasPagarTicket, fileName, "application/pdf");
        }
        catch (Exception exception)
        {
            await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private async Task<byte[]?> ReadAsync(string fileName)
    {
        try
        {
            var file = await _files.GetFileBase64Async(fileName, _settings.CuentasPagarTicket);
            string? data = file?.Base64;

            return string.IsNullOrWhiteSpace(data) ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<CxPBill?> FindAsync(Guid cxpBillId, string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        if (user?.CorporationId == null) return null;

        return await _context.CxPBills
            .AsNoTracking()
            .Include(item => item.Technician)
            .Include(item => item.WorkOrder!)
                .ThenInclude(order => order.Vehicle)
            .Include(item => item.CxPBillDetails)
            .FirstOrDefaultAsync(item => item.CxPBillId == cxpBillId && item.CorporationId == user.CorporationId);
    }

    private async Task<byte[]?> BuildAsync(CxPBill bill, Guid? paymentId, int offsetMinutes)
    {
        List<CxPBillDetail> all = bill.CxPBillDetails!.OrderBy(item => item.DateCreated).ThenByDescending(item => item.PreviousBalance).ToList();
        CxPBillDetail? last = paymentId == null ? all.LastOrDefault() : all.FirstOrDefault(item => item.CxPBillDetailId == paymentId);
        if (last == null) return null;

        //El recibo final lista todos los pagos; el de un abono solo el suyo
        bool isFinal = paymentId == null && bill.Paid;
        List<CxPBillDetail> included = isFinal ? all : [last];

        var corporation = await _context.Corporations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.CorporationId == bill.CorporationId);

        var order = bill.WorkOrder;

        return _pdf.Create(new PaymentTicketDTO
        {
            CorporationName = corporation?.Name ?? string.Empty,
            CorporationDocument = corporation?.NroDocument,
            CorporationAddress = corporation?.Address,
            CorporationPhone = string.Join(" - ", new[] { corporation?.Phone, corporation?.Phone2 }.Where(phone => !string.IsNullOrWhiteSpace(phone))),
            Logo = await GetLogoAsync(corporation?.Imagen),
            Number = bill.PaymentOrderNumber ?? string.Empty,
            Date = last.DateCreated.AddMinutes(offsetMinutes),
            Title = _localizer[nameof(Resource.Ticket_TechTitle)],
            Rows =
            [
                new() { Label = _localizer[nameof(Resource.WorkOrder_Technician)], Value = bill.TechnicianName },
                new() { Label = _localizer[nameof(Resource.Document)], Value = bill.Technician?.Document },
                new() { Label = _localizer[nameof(Resource.Ticket_Order)], Value = $"#{bill.WorkOrderNumber}" },
                new() { Label = _localizer[nameof(Resource.Service)], Value = bill.ServiceName },
                new() { Label = _localizer[nameof(Resource.Invoice_Vehicle)], Value = order?.Vehicle == null ? null : $"{order.VehiclePlate ?? order.Vehicle.Plate} {order.Vehicle.Brand} {order.Vehicle.Model}" }
            ],
            PreviousBalance = isFinal ? bill.Total : last.PreviousBalance,
            Payments = included
                .Select(item => new PaymentTicketLineDTO
                {
                    Label = $"{_enums.GetLocalizedName(item.PaymentMethod)} {item.DateCreated.AddMinutes(offsetMinutes):d}",
                    Amount = item.PaymentAmount
                })
                .ToList(),
            Balance = isFinal ? bill.Balance : last.RemainingBalance,
            PaidInFull = isFinal || (bill.Paid && last.RemainingBalance <= 0),
            Footer = $"{_localizer[nameof(Resource.Ticket_PaidBy)]}: {last.RegisteredByName}",
            SignatureLabel = _localizer[nameof(Resource.Ticket_Signature)]
        });
    }

    //Si el logo no se puede leer, el recibo sale sin el
    private async Task<byte[]?> GetLogoAsync(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        try
        {
            var file = await _files.GetFileBase64Async(fileName, _settings.ImgCorporation);
            string? data = file?.Base64;

            return data == null ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
