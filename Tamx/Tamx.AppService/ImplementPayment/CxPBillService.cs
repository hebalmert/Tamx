using Tamx.DomainLogic.EntitiesPortalDTO;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesPayment;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayment;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPayment;

public class CxPBillService : ICxPBillService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly ICxPTicketService _tickets;

    public CxPBillService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        ICxPTicketService tickets)
    {
        _tickets = tickets;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<CxPBill>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<CxPBill>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxPBills
                .AsNoTracking()
                .Include(item => item.CxPBillDetails)
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.PaymentOrderNumber!.Contains(filter)
                    || item.TechnicianName.Contains(filter)
                    || item.ServiceName.Contains(filter)
                    || item.WorkOrderNumber.ToString().Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<CxPBill> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<CxPBill>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<CxPBill>>(exception);
        }
    }

    //Cifras de la pantalla. "Hoy" es el dia del navegador, no el de UTC
    public async Task<ActionResponse<CxPSummaryDTO>> GetSummaryAsync(int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<CxPSummaryDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            DateTime start = DateTime.UtcNow.AddMinutes(offsetMinutes).Date.AddMinutes(-offsetMinutes);
            DateTime end = start.AddDays(1);

            var open = _context.CxPBills
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId && !item.Paid);

            var summary = new CxPSummaryDTO
            {
                Pending = await open.SumAsync(item => item.Balance),
                OpenAccounts = await open.CountAsync(),
                PaidToday = await _context.CxPBills
                    .Where(item => item.CorporationId == user.CorporationId)
                    .SelectMany(item => item.CxPBillDetails!)
                    .Where(detail => detail.DateCreated >= start && detail.DateCreated < end)
                    .SumAsync(detail => detail.PaymentAmount)
            };

            return Success(summary);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CxPSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<CxPBill>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            CxPBill? result = user == null
                ? null
                : await _context.CxPBills
                    .AsNoTracking()
                    .Include(item => item.CxPBillDetails)
                    .FirstOrDefaultAsync(item =>
                        item.CxPBillId == id
                        && item.CorporationId == user.CorporationId);

            return result == null
                ? Fail<CxPBill>(nameof(Resource.Generic_IdNotFound))
                : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<CxPBill>(exception);
        }
    }

    public async Task<ActionResponse<CxPBill>> PayAsync(
        CxPBillPaymentDTO model,
        string username)
    {
        User? user = await GetCorporateUserAsync(username);
        CxPBill? bill = user == null
            ? null
            : await _context.CxPBills
                .Include(item => item.CxPBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxPBillId == model.CxPBillId
                    && item.CorporationId == user.CorporationId);

        if (bill == null || user == null)
        {
            return Fail<CxPBill>(nameof(Resource.Generic_IdNotFound));
        }

        decimal payment = decimal.Round(model.PaymentAmount, 2);

        if (bill.Paid
            || !Enum.IsDefined(model.PaymentMethod)
            || payment <= 0
            || payment > bill.Balance)
        {
            return Fail<CxPBill>(nameof(Resource.Generic_InvalidModel));
        }

        try
        {
            await _transaction.BeginTransactionAsync();

            DateTime utcNow = DateTime.UtcNow;
            decimal previousBalance = bill.Balance;
            decimal remainingBalance = previousBalance - payment;
            string registeredByName = $"{user.FirstName} {user.LastName}".Trim();

            var detail = new CxPBillDetail
            {
                CxPBillId = bill.CxPBillId,
                DateCreated = utcNow,
                PaymentMethod = model.PaymentMethod,
                Reference = model.Reference?.Trim(),
                Comment = model.Comment?.Trim(),
                PreviousBalance = previousBalance,
                PaymentAmount = payment,
                RemainingBalance = remainingBalance,
                CorporationId = user.CorporationId!.Value,
                UserId = user.Id,
                RegisteredByName = registeredByName
            };

            bill.Balance = remainingBalance;
            bill.Paid = remainingBalance == 0;
            bill.DatePaid = bill.Paid ? utcNow : null;

            _context.CxPBillDetails.Add(detail);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            //Cuenta pagada: se genera y guarda el recibo final
            if (bill.Paid) await _tickets.StoreAsync(bill.CxPBillId, model.OffsetMinutes, username);
            return Success(bill);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<CxPBill>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<TechBillDTO>>> GetMyAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? technicianId = user == null
                ? null
                : await GetTechnicianIdAsync(user);

            if (!technicianId.HasValue)
            {
                return Fail<IEnumerable<TechBillDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxPBills
                .AsNoTracking()
                .Include(item => item.CxPBillDetails)
                .Where(item =>
                    item.CorporationId == user!.CorporationId
                    && item.TechnicianId == technicianId.Value);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.PaymentOrderNumber!.Contains(filter)
                    || item.ServiceName.Contains(filter)
                    || item.WorkOrderNumber.ToString().Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<CxPBill> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<TechBillDTO>>(result.Select(bill => ToDto(bill)).ToList());
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<TechBillDTO>>(exception);
        }
    }

    public async Task<ActionResponse<TechnicianPaymentSummaryDTO>> GetMySummaryAsync(
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? technicianId = user == null
                ? null
                : await GetTechnicianIdAsync(user);

            if (!technicianId.HasValue)
            {
                return Fail<TechnicianPaymentSummaryDTO>(
                    nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.CxPBills
                .AsNoTracking()
                .Where(item =>
                    item.CorporationId == user!.CorporationId
                    && item.TechnicianId == technicianId.Value);

            var summary = new TechnicianPaymentSummaryDTO
            {
                TotalGenerated = await query.SumAsync(item => (decimal?)item.Total) ?? 0,
                PendingBalance = await query.SumAsync(item => (decimal?)item.Balance) ?? 0,
                PendingCount = await query.CountAsync(item => !item.Paid),
                PaidCount = await query.CountAsync(item => item.Paid)
            };

            summary.TotalPaid = summary.TotalGenerated - summary.PendingBalance;
            return Success(summary);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<TechnicianPaymentSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<TechBillDTO>> GetMyAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);
            Guid? technicianId = user == null
                ? null
                : await GetTechnicianIdAsync(user);

            if (!technicianId.HasValue)
            {
                return Fail<TechBillDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            CxPBill? result = await _context.CxPBills
                .AsNoTracking()
                .Include(item => item.CxPBillDetails)
                .FirstOrDefaultAsync(item =>
                    item.CxPBillId == id
                    && item.CorporationId == user!.CorporationId
                    && item.TechnicianId == technicianId.Value);

            return result == null
                ? Fail<TechBillDTO>(nameof(Resource.Generic_IdNotFound))
                : Success(ToDto(result));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<TechBillDTO>(exception);
        }
    }

    public async Task<ActionResponse<byte[]>> GetMyTicketAsync(Guid id, Guid? paymentId, int offsetMinutes, string username)
    {
        //Primero se confirma que el pago es de este tecnico
        ActionResponse<TechBillDTO> bill = await GetMyAsync(id, username);
        if (!bill.WasSuccess)
        {
            return new ActionResponse<byte[]> { WasSuccess = false, Message = bill.Message };
        }

        return await _tickets.GetAsync(id, paymentId, offsetMinutes, username);
    }

    private static TechBillDTO ToDto(CxPBill bill)
    {
        return new TechBillDTO
        {
            CxPBillId = bill.CxPBillId,
            DateCreated = bill.DateCreated,
            PaymentOrderNumber = bill.PaymentOrderNumber,
            WorkOrderNumber = bill.WorkOrderNumber,
            ServiceName = bill.ServiceName,
            TechnicianName = bill.TechnicianName,
            Total = bill.Total,
            Balance = bill.Balance,
            Paid = bill.Paid,
            CxPBillDetails = (bill.CxPBillDetails ?? [])
                .Select(payment => new TechBillPaymentDTO
                {
                    CxPBillDetailId = payment.CxPBillDetailId,
                    DateCreated = payment.DateCreated,
                    PaymentMethod = payment.PaymentMethod,
                    Reference = payment.Reference,
                    Comment = payment.Comment,
                    PreviousBalance = payment.PreviousBalance,
                    PaymentAmount = payment.PaymentAmount,
                    RemainingBalance = payment.RemainingBalance
                })
                .ToList()
        };
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private async Task<Guid?> GetTechnicianIdAsync(User user)
    {
        return await _context.Technicians
            .AsNoTracking()
            .Where(item =>
                item.CorporationId == user.CorporationId
                && item.Active
                && item.UserName == user.UserName)
            .Select(item => (Guid?)item.TechnicianId)
            .FirstOrDefaultAsync();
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
