using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesPayment;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPayment;

public class CxCBillService : ICxCBillService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IRegisterService _registerService;
    private readonly ICxCTicketService _tickets;

    public CxCBillService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IRegisterService registerService,
        ICxCTicketService tickets)
    {
        _tickets = tickets;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _registerService = registerService;
    }

    public async Task<ActionResponse<IEnumerable<CxCBillListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<CxCBillListDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxCBills
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.CollectionNumber!.Contains(filter)
                    || item.ClientName.Contains(filter)
                    || item.Description.Contains(filter)
                    || item.Sell!.InvoiceNumber!.Contains(filter)
                    || item.Sell.WorkOrder!.VehiclePlate!.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<CxCBillListDTO> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .Select(item => new CxCBillListDTO
                {
                    CxCBillId = item.CxCBillId,
                    DateCreated = item.DateCreated,
                    CollectionNumber = item.CollectionNumber,
                    ClientName = item.ClientName,
                    InvoiceNumber = item.Sell!.InvoiceNumber,
                    Plate = item.Sell.WorkOrder!.VehiclePlate ?? item.Sell.WorkOrder.Vehicle!.Plate,
                    Total = item.Total,
                    PaidAmount = item.CxCBillDetails!.Sum(detail => detail.PaymentAmount),
                    DiscountAmount = item.CxCBillDetails!.Sum(detail => detail.DiscountAmount),
                    Balance = item.Balance,
                    Paid = item.Paid,
                    Cancelled = item.Cancelled
                })
                .ToListAsync();

            return Success<IEnumerable<CxCBillListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<CxCBillListDTO>>(exception);
        }
    }

    //offsetMinutes es la diferencia del navegador con UTC, para saber cuando empieza hoy
    public async Task<ActionResponse<CxCSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<CxCSummaryDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            DateTime start = DateTime.UtcNow.AddMinutes(offsetMinutes).Date.AddMinutes(-offsetMinutes);
            DateTime end = start.AddDays(1);

            var open = _context.CxCBills
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && !item.Cancelled && !item.Paid);

            var summary = new CxCSummaryDTO
            {
                Pending = await open.SumAsync(item => item.Balance),
                OpenAccounts = await open.CountAsync(),
                CollectedToday = await _context.CxCBills
                    .Where(item => item.CorporationId == user.CorporationId && !item.Cancelled)
                    .SelectMany(item => item.CxCBillDetails!)
                    .Where(detail => detail.DateCreated >= start && detail.DateCreated < end)
                    .SumAsync(detail => detail.PaymentAmount)
            };

            return new ActionResponse<CxCSummaryDTO> { WasSuccess = true, Result = summary };
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CxCSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<CxCBill>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            CxCBill? result = user == null
                ? null
                : await _context.CxCBills
                    .AsNoTracking()
                    .Include(item => item.Sell)
                        .ThenInclude(item => item!.SellDetails)
                    .Include(item => item.CxCBillDetails)
                    .FirstOrDefaultAsync(item =>
                        item.CxCBillId == id
                        && item.CorporationId == user.CorporationId);

            return result == null
                ? Fail<CxCBill>(nameof(Resource.Generic_IdNotFound))
                : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CxCBill>(exception);
        }
    }

    public async Task<ActionResponse<CxCBill>> PayAsync(
        CxCBillPaymentDTO model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);
        CxCBill? bill = user == null
            ? null
            : await _context.CxCBills
                .Include(item => item.Sell)
                .Include(item => item.CxCBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxCBillId == model.CxCBillId
                    && item.CorporationId == user.CorporationId);

        if (bill == null || user == null)
        {
            return Fail<CxCBill>(nameof(Resource.Generic_IdNotFound));
        }

        decimal payment = decimal.Round(model.PaymentAmount, 2);
        decimal discount = decimal.Round(model.DiscountAmount, 2);
        decimal appliedAmount = payment + discount;

        if (bill.Paid
            || bill.Cancelled
            || !Enum.IsDefined(model.PaymentMethod)
            || payment < 0
            || discount < 0
            || appliedAmount <= 0
            || appliedAmount > bill.Balance
            || discount > 0 && string.IsNullOrWhiteSpace(model.Comment))
        {
            return Fail<CxCBill>(nameof(Resource.Generic_InvalidModel));
        }

        try
        {
            await _transaction.BeginTransactionAsync();

            DateTime utcNow = DateTime.UtcNow;
            decimal previousBalance = bill.Balance;
            decimal remainingBalance = previousBalance - appliedAmount;
            string registeredByName = $"{user.FirstName} {user.LastName}".Trim();
            int paymentNumber = await _registerService.GetNextNumberAsync(
                RegisterNumberType.ClientPayment,
                user.CorporationId!.Value);

            var detail = new CxCBillDetail
            {
                PaymentNumber = $"RC-{paymentNumber:0000000}",
                CxCBillId = bill.CxCBillId,
                DateCreated = utcNow,
                PaymentMethod = model.PaymentMethod,
                Reference = model.Reference?.Trim(),
                Comment = model.Comment?.Trim(),
                PreviousBalance = previousBalance,
                PaymentAmount = payment,
                DiscountAmount = discount,
                RemainingBalance = remainingBalance,
                CorporationId = user.CorporationId.Value,
                UserId = user.Id,
                RegisteredByName = registeredByName
            };

            bill.Balance = remainingBalance;
            bill.Paid = remainingBalance == 0;
            bill.DatePaid = bill.Paid ? utcNow : null;

            if (bill.Sell != null)
            {
                bill.Sell.Paid = bill.Paid;
                bill.Sell.DatePaid = bill.DatePaid;
            }

            _context.CxCBillDetails.Add(detail);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            //Cuenta pagada: se genera y guarda el recibo final
            if (bill.Paid) await _tickets.StoreAsync(bill.CxCBillId, model.OffsetMinutes, username);
            return Success(bill);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<CxCBill>(exception);
        }
    }

    public async Task<ActionResponse<CxCBill>> CancelAsync(
        CxCBillCancelDTO model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);
        CxCBill? bill = user == null
            ? null
            : await _context.CxCBills
                .Include(item => item.Sell)
                .Include(item => item.CxCBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxCBillId == model.CxCBillId
                    && item.CorporationId == user.CorporationId);

        if (bill == null || user == null)
        {
            return Fail<CxCBill>(nameof(Resource.Generic_IdNotFound));
        }

        if (bill.Paid
            || bill.Cancelled
            || bill.CxCBillDetails?.Count > 0
            || string.IsNullOrWhiteSpace(model.Reason))
        {
            return Fail<CxCBill>(nameof(Resource.Generic_InvalidModel));
        }

        DateTime utcNow = DateTime.UtcNow;
        string cancelledByName = $"{user.FirstName} {user.LastName}".Trim();
        bill.Cancelled = true;
        bill.DateCancelled = utcNow;
        bill.CancellationReason = model.Reason.Trim();
        bill.CancelledByUserId = user.Id;
        bill.CancelledByName = cancelledByName;
        bill.Balance = 0;

        if (bill.Sell != null)
        {
            bill.Sell.Cancelled = true;
            bill.Sell.DateCancelled = utcNow;
        }

        try
        {
            await _transaction.BeginTransactionAsync();
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(bill);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<CxCBill>(exception);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resource)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resource]
        };
    }

    private static ActionResponse<T> Success<T>(T result)
    {
        return new ActionResponse<T>
        {
            WasSuccess = true,
            Result = result
        };
    }
}
