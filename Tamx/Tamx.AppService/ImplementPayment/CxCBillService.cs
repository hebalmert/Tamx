using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesPayment;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayment;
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

    public CxCBillService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IRegisterService registerService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _registerService = registerService;
    }

    public async Task<ActionResponse<IEnumerable<CxCBill>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<CxCBill>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxCBills
                .AsNoTracking()
                .Include(item => item.Sell)
                .Include(item => item.CxCBillDetails)
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.CollectionNumber!.Contains(filter)
                    || item.ClientName.Contains(filter)
                    || item.Description.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<CxCBill> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<CxCBill>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<CxCBill>>(exception);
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
