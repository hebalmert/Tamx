using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePayroll;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayroll;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPayroll;

public class PayrollService : IPayrollService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public PayrollService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<PayrollPeriod>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<PayrollPeriod>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.PayrollPeriods
                .AsNoTracking()
                .Where(period => period.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                query = query.Where(period =>
                    EF.Functions.Like(period.PeriodName, $"%{pagination.Filter.Trim()}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var periods = await query
                .OrderByDescending(period => period.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<PayrollPeriod>>(periods);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PayrollPeriod>>(exception);
        }
    }

    public async Task<ActionResponse<PayrollPeriod>> GetAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<PayrollPeriod>(nameof(Resource.Generic_AuthIdFail));

        var period = await _context.PayrollPeriods
            .AsNoTracking()
            .Include(item => item.Details)
            .FirstOrDefaultAsync(item => item.PayrollPeriodId == id
                                      && item.CorporationId == user.CorporationId);

        return period == null
            ? Fail<PayrollPeriod>(nameof(Resource.Generic_IdNotFound))
            : Success(period);
    }

    public async Task<ActionResponse<PayrollPeriod>> GenerateAsync(PayrollGenerateDTO dto, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<PayrollPeriod>(nameof(Resource.Generic_AuthIdFail));

        if (string.IsNullOrWhiteSpace(dto.PeriodName)
            || dto.EndDate < dto.StartDate)
        {
            return Fail<PayrollPeriod>(nameof(Resource.Generic_InvalidModel));
        }

        await _transaction.BeginTransactionAsync();

        try
        {
            var employees = await _context.Employees
                .AsNoTracking()
                .Where(employee => employee.CorporationId == user.CorporationId
                                && employee.Active)
                .OrderBy(employee => employee.FirstName)
                .ThenBy(employee => employee.LastName)
                .ToListAsync();

            var period = new PayrollPeriod
            {
                PayrollPeriodId = Guid.Empty,
                DateCreated = DateTime.Today,
                PeriodName = dto.PeriodName.Trim(),
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                CorporationId = user.CorporationId!.Value,
                Details = new List<PayrollDetail>()
            };

            foreach (var employee in employees)
            {
                period.Details.Add(new PayrollDetail
                {
                    PayrollDetailId = Guid.Empty,
                    EmployeeId = employee.EmployeeId,
                    EmployeeName = employee.FirstName + " " + employee.LastName,
                    Position = employee.Position,
                    Amount = employee.MonthlySalary,
                    CorporationId = user.CorporationId!.Value
                });
            }

            period.Total = employees.Sum(employee => employee.MonthlySalary);

            _context.PayrollPeriods.Add(period);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(period);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<PayrollPeriod>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

        var period = await _context.PayrollPeriods
            .FirstOrDefaultAsync(item => item.PayrollPeriodId == id
                                      && item.CorporationId == user.CorporationId);

        if (period == null)
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        _context.PayrollPeriods.Remove(period);
        await _transaction.SaveChangesAsync();

        return Success(true);
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private ActionResponse<T> Fail<T>(string resourceName)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resourceName]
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
