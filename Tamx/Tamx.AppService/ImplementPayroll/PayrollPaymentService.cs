using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePayroll;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;

namespace Tamx.AppService.ImplementPayroll;

//Pagos de nomina uno por uno, para buscarlos por fecha o empleado
public class PayrollPaymentService : IPayrollPaymentService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public PayrollPaymentService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<PayrollPaymentDTO>>> GetAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<PayrollPaymentDTO>>(nameof(Resource.Generic_AuthIdFail));

            var query = Filtered(user.CorporationId!.Value, pagination, employeeId, offsetMinutes);

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var result = await query
                .OrderByDescending(detail => detail.PayrollPeriod!.DateCreated)
                .ThenBy(detail => detail.EmployeeName)
                .Paginate(pagination)
                .Select(detail => new PayrollPaymentDTO
                {
                    PayrollDetailId = detail.PayrollDetailId,
                    EmployeeName = detail.EmployeeName,
                    Position = detail.Position,
                    Email = detail.Employee!.Email,
                    PeriodName = detail.PayrollPeriod!.PeriodName,
                    StartDate = detail.PayrollPeriod.StartDate,
                    EndDate = detail.PayrollPeriod.EndDate,
                    PaidDate = detail.PayrollPeriod.DateCreated,
                    Amount = detail.Amount,
                    TicketSentDate = detail.TicketSentDate
                })
                .ToListAsync();

            return Success<IEnumerable<PayrollPaymentDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PayrollPaymentDTO>>(exception);
        }
    }

    public async Task<ActionResponse<PayrollPaymentSummaryDTO>> GetSummaryAsync(PaginationDTO pagination, Guid? employeeId, int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<PayrollPaymentSummaryDTO>(nameof(Resource.Generic_AuthIdFail));

            var query = Filtered(user.CorporationId!.Value, pagination, employeeId, offsetMinutes);

            return Success(new PayrollPaymentSummaryDTO
            {
                Payments = await query.CountAsync(),
                Total = await query.SumAsync(detail => detail.Amount),
                Pending = await query
                    .Where(detail => detail.TicketSentDate == null
                                  && detail.Employee!.Email != null
                                  && detail.Employee.Email != "")
                    .Select(detail => detail.PayrollDetailId)
                    .ToListAsync()
            });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PayrollPaymentSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchEmployeesAsync(string? filter, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            string text = filter?.Trim() ?? string.Empty;

            var result = await _context.Employees
                .AsNoTracking()
                .Where(employee => employee.CorporationId == user.CorporationId
                                && ((employee.FirstName + " " + employee.LastName).Contains(text)
                                    || employee.Document.Contains(text)))
                .OrderBy(employee => employee.FirstName)
                .ThenBy(employee => employee.LastName)
                .Take(15)
                .Select(employee => new GuidItemModel
                {
                    Value = employee.EmployeeId,
                    Name = employee.FirstName + " " + employee.LastName + " - " + employee.Document
                })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    //El intervalo se mira contra la fecha en que se pago (guardada en UTC)
    private IQueryable<PayrollDetail> Filtered(int corporationId, PaginationDTO pagination, Guid? employeeId, int offsetMinutes)
    {
        var query = _context.PayrollDetails
            .AsNoTracking()
            .Where(detail => detail.CorporationId == corporationId);

        if (TryDate(pagination.DateStart, out DateTime from))
        {
            DateTime start = from.AddMinutes(-offsetMinutes);
            query = query.Where(detail => detail.PayrollPeriod!.DateCreated >= start);
        }

        if (TryDate(pagination.DateEnd, out DateTime to))
        {
            DateTime next = to.AddDays(1).AddMinutes(-offsetMinutes);
            query = query.Where(detail => detail.PayrollPeriod!.DateCreated < next);
        }

        if (employeeId != null)
        {
            query = query.Where(detail => detail.EmployeeId == employeeId);
        }

        return query;
    }

    private static bool TryDate(string? value, out DateTime date)
    {
        return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
