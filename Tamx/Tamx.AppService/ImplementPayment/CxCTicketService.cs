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

public class CxCTicketService : ICxCTicketService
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

    public CxCTicketService(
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

    public async Task<ActionResponse<byte[]>> GetAsync(Guid cxcBillId, Guid? paymentId, int offsetMinutes, string username)
    {
        try
        {
            CxCBill? bill = await FindAsync(cxcBillId, username);
            if (bill == null) return Fail<byte[]>(_localizer[nameof(Resource.Generic_IdNotFound)]);
            if (bill.Cancelled || (bill.CxCBillDetails?.Count ?? 0) == 0) return Fail<byte[]>(_localizer[nameof(Resource.Ticket_NoPayments)]);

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

    public async Task<ActionResponse<bool>> SendAsync(Guid cxcBillId, int offsetMinutes, string username)
    {
        try
        {
            ActionResponse<byte[]> ticket = await GetAsync(cxcBillId, null, offsetMinutes, username);
            if (!ticket.WasSuccess) return Fail<bool>(ticket.Message!);

            CxCBill bill = (await FindAsync(cxcBillId, username))!;
            string? email = await _context.Clients
                .Where(item => item.ClientId == bill.ClientId && item.CorporationId == bill.CorporationId)
                .Select(item => item.Email)
                .FirstOrDefaultAsync();

            return await _mail.SendPdfAsync(bill.CorporationId, email, bill.ClientName,
                _localizer[nameof(Resource.Ticket_Title)], _localizer[nameof(Resource.Mail_TicketMessage)],
                $"recibo-{bill.CollectionNumber}.pdf", ticket.Result!);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task StoreAsync(Guid cxcBillId, int offsetMinutes, string username)
    {
        try
        {
            CxCBill? bill = await FindAsync(cxcBillId, username);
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

    private static string FileName(CxCBill bill) => $"{bill.CxCBillId}.pdf";

    private async Task SaveAsync(string fileName, byte[] pdf)
    {
        try
        {
            await _files.SaveFileAsync(pdf, fileName, _settings.CuentasCobrarTicket, fileName, "application/pdf");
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
            var file = await _files.GetFileBase64Async(fileName, _settings.CuentasCobrarTicket);
            string? data = file?.Base64;

            return string.IsNullOrWhiteSpace(data) ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<CxCBill?> FindAsync(Guid cxcBillId, string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        if (user?.CorporationId == null) return null;

        return await _context.CxCBills
            .AsNoTracking()
            .Include(item => item.Sell!)
                .ThenInclude(sell => sell.WorkOrder!)
                    .ThenInclude(order => order.Vehicle)
            .Include(item => item.CxCBillDetails)
            .FirstOrDefaultAsync(item => item.CxCBillId == cxcBillId && item.CorporationId == user.CorporationId);
    }

    private async Task<byte[]?> BuildAsync(CxCBill bill, Guid? paymentId, int offsetMinutes)
    {
        List<CxCBillDetail> all = bill.CxCBillDetails!.OrderBy(item => item.DateCreated).ThenByDescending(item => item.PreviousBalance).ToList();
        CxCBillDetail? last = paymentId == null ? all.LastOrDefault() : all.FirstOrDefault(item => item.CxCBillDetailId == paymentId);
        if (last == null) return null;

        //El recibo final lista todos los pagos; el de un abono solo el suyo
        bool isFinal = paymentId == null && bill.Paid;
        List<CxCBillDetail> included = isFinal ? all : [last];

        var corporation = await _context.Corporations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.CorporationId == bill.CorporationId);

        var order = bill.Sell?.WorkOrder;

        return _pdf.Create(new PaymentTicketDTO
        {
            CorporationName = corporation?.Name ?? string.Empty,
            CorporationDocument = corporation?.NroDocument,
            CorporationAddress = corporation?.Address,
            CorporationPhone = string.Join(" - ", new[] { corporation?.Phone, corporation?.Phone2 }.Where(phone => !string.IsNullOrWhiteSpace(phone))),
            Logo = await GetLogoAsync(corporation?.Imagen),
            Number = isFinal ? bill.CollectionNumber ?? string.Empty : last.PaymentNumber ?? bill.CollectionNumber ?? string.Empty,
            Date = last.DateCreated.AddMinutes(offsetMinutes),
            Title = _localizer[nameof(Resource.Ticket_Title)],
            Rows =
            [
                new() { Label = _localizer[nameof(Resource.Client)], Value = bill.ClientName },
                new() { Label = _localizer[nameof(Resource.Invoice_Title)], Value = bill.Sell?.InvoiceNumber },
                new() { Label = _localizer[nameof(Resource.CxC_Account)], Value = bill.CollectionNumber },
                new() { Label = _localizer[nameof(Resource.Invoice_Vehicle)], Value = order?.Vehicle == null ? bill.Sell?.VehicleName : $"{order.VehiclePlate ?? order.Vehicle.Plate} {order.Vehicle.Brand} {order.Vehicle.Model}" }
            ],
            PreviousBalance = isFinal ? bill.Total : last.PreviousBalance,
            Payments = included
                .Select(item => new PaymentTicketLineDTO
                {
                    Label = $"{_enums.GetLocalizedName(item.PaymentMethod)} {item.DateCreated.AddMinutes(offsetMinutes):d}",
                    Amount = item.PaymentAmount
                })
                .ToList(),
            Discount = included.Sum(item => item.DiscountAmount),
            Balance = isFinal ? bill.Balance : last.RemainingBalance,
            PaidInFull = isFinal || (bill.Paid && last.RemainingBalance <= 0),
            Footer = $"{_localizer[nameof(Resource.Ticket_ReceivedBy)]}: {last.RegisteredByName}",
            Thanks = _localizer[nameof(Resource.Ticket_Thanks)]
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
