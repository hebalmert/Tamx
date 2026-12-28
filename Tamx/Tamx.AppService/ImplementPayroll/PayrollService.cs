using Tamx.DomainLogic.EnumTypes;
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
    private readonly IPayrollTicketService _tickets;

    public PayrollService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        ITransactionManager transaction,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IPayrollTicketService tickets)
    {
        _tickets = tickets;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _transaction = transaction;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<IEnumerable<PayrollListDTO>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<PayrollListDTO>>(nameof(Resource.Generic_AuthIdFail));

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
                .Select(period => new PayrollListDTO
                {
                    PayrollPeriodId = period.PayrollPeriodId,
                    DateCreated = period.DateCreated,
                    PeriodName = period.PeriodName,
                    StartDate = period.StartDate,
                    EndDate = period.EndDate,
                    Employees = period.Details!.Count(),
                    Total = period.Total
                })
                .ToListAsync();

            return Success<IEnumerable<PayrollListDTO>>(periods);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<PayrollListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<PayrollSummaryDTO>> GetSummaryAsync(string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<PayrollSummaryDTO>(nameof(Resource.Generic_AuthIdFail));

            var active = _context.Employees
                .AsNoTracking()
                .Where(employee => employee.CorporationId == user.CorporationId && employee.Active);

            var last = await _context.PayrollPeriods
                .AsNoTracking()
                .Where(period => period.CorporationId == user.CorporationId)
                .OrderByDescending(period => period.DateCreated)
                .FirstOrDefaultAsync();

            return Success(new PayrollSummaryDTO
            {
                ActiveEmployees = await active.CountAsync(),
                MonthlySalaries = await active.SumAsync(employee => employee.MonthlySalary),
                LastPeriodName = last?.PeriodName,
                LastTotal = last?.Total ?? 0
            });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PayrollSummaryDTO>(exception);
        }
    }

    public async Task<ActionResponse<PayrollViewDTO>> GetAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<PayrollViewDTO>(nameof(Resource.Generic_AuthIdFail));

            var period = await _context.PayrollPeriods
                .AsNoTracking()
                .Where(item => item.PayrollPeriodId == id && item.CorporationId == user.CorporationId)
                .Select(item => new PayrollViewDTO
                {
                    PeriodName = item.PeriodName,
                    StartDate = item.StartDate,
                    EndDate = item.EndDate,
                    Total = item.Total,
                    Lines = item.Details!
                        .OrderBy(detail => detail.EmployeeName)
                        .Select(detail => new PayrollLineDTO
                        {
                            PayrollDetailId = detail.PayrollDetailId,
                            EmployeeName = detail.EmployeeName,
                            Position = detail.Position,
                            Email = detail.Employee!.Email,
                            Amount = detail.Amount
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            return period == null
                ? Fail<PayrollViewDTO>(nameof(Resource.Generic_IdNotFound))
                : Success(period);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PayrollViewDTO>(exception);
        }
    }

    public async Task<ActionResponse<PayrollSettingDTO>> GetSettingAsync(string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<PayrollSettingDTO>(nameof(Resource.Generic_AuthIdFail));

            return Success(await SettingAsync(user.CorporationId!.Value));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PayrollSettingDTO>(exception);
        }
    }

    public async Task<ActionResponse<PayrollSettingDTO>> SaveSettingAsync(PayrollSettingDTO model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<PayrollSettingDTO>(nameof(Resource.Generic_AuthIdFail));

        if (!model.IsComplete)
            return Fail<PayrollSettingDTO>(nameof(Resource.Generic_InvalidModel));

        try
        {
            await _transaction.BeginTransactionAsync();

            var setting = await _context.PayrollSettings
                .FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId);

            if (setting == null)
            {
                setting = new PayrollSetting { CorporationId = user.CorporationId!.Value };
                _context.PayrollSettings.Add(setting);
            }

            setting.Frequency = model.Frequency;
            setting.PayDay = model.PayDay;

            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<PayrollSettingDTO>(exception);
        }
    }

    public async Task<ActionResponse<PayrollPreviewDTO>> PreviewAsync(DateTime date, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<PayrollPreviewDTO>(nameof(Resource.Generic_AuthIdFail));

            return Success(await BuildPreviewAsync(user.CorporationId!.Value, date));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<PayrollPreviewDTO>(exception);
        }
    }

    public async Task<ActionResponse<PayrollPeriod>> GenerateAsync(PayrollGenerateDTO dto, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<PayrollPeriod>(nameof(Resource.Generic_AuthIdFail));

        try
        {
            await _transaction.BeginTransactionAsync();

            int corporationId = user.CorporationId!.Value;
            PayrollPreviewDTO preview = await BuildPreviewAsync(corporationId, dto.Date);

            string? problem = !Enum.IsDefined(preview.Frequency) ? nameof(Resource.Payroll_NeedSetting)
                : preview.AlreadyGenerated ? nameof(Resource.Payroll_AlreadyGenerated)
                : preview.Lines.Count == 0 ? nameof(Resource.Payroll_NoEmployees)
                : !Enum.IsDefined(dto.PaymentMethod) ? nameof(Resource.Pay_NeedMethod)
                : null;

            if (problem != null)
            {
                await _transaction.RollbackTransactionAsync();
                return Fail<PayrollPeriod>(problem);
            }

            var employees = await _context.Employees
                .AsNoTracking()
                .Where(employee => employee.CorporationId == corporationId && employee.Active)
                .OrderBy(employee => employee.FirstName)
                .ThenBy(employee => employee.LastName)
                .ToListAsync();

            PayrollSettingDTO setting = await SettingAsync(corporationId);
            int number = PayrollCalendar.Period(setting.Frequency, setting.PayDay, dto.Date).Number;

            var period = new PayrollPeriod
            {
                DateCreated = DateTime.UtcNow,
                PeriodName = preview.PeriodName,
                PaymentMethod = dto.PaymentMethod,
                StartDate = preview.StartDate,
                EndDate = preview.EndDate,
                CorporationId = corporationId,
                Details = employees
                    .Select(employee => new PayrollDetail
                    {
                        EmployeeId = employee.EmployeeId,
                        EmployeeName = employee.FirstName + " " + employee.LastName,
                        Position = employee.Position,
                        Amount = PayrollCalendar.Amount(preview.Frequency, employee.MonthlySalary, preview.EndDate, number),
                        CorporationId = corporationId
                    })
                    .ToList()
            };

            period.Total = period.Details.Sum(detail => detail.Amount);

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

    private async Task<PayrollSettingDTO> SettingAsync(int corporationId)
    {
        return await _context.PayrollSettings
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId)
            .Select(item => new PayrollSettingDTO { Frequency = item.Frequency, PayDay = item.PayDay })
            .FirstOrDefaultAsync() ?? new PayrollSettingDTO();
    }

    private async Task<PayrollPreviewDTO> BuildPreviewAsync(int corporationId, DateTime date)
    {
        PayrollSettingDTO setting = await SettingAsync(corporationId);
        if (!setting.IsComplete) return new PayrollPreviewDTO();

        PayrollFrequency frequency = setting.Frequency;
        var (start, end, number) = PayrollCalendar.Period(frequency, setting.PayDay, date);

        var employees = await _context.Employees
            .AsNoTracking()
            .Where(employee => employee.CorporationId == corporationId && employee.Active)
            .OrderBy(employee => employee.FirstName)
            .ThenBy(employee => employee.LastName)
            .ToListAsync();

        var lines = employees
            .Select(employee => new PayrollLineDTO
            {
                EmployeeName = employee.FirstName + " " + employee.LastName,
                Position = employee.Position,
                Email = employee.Email,
                MonthlySalary = employee.MonthlySalary,
                Amount = PayrollCalendar.Amount(frequency, employee.MonthlySalary, end, number)
            })
            .ToList();

        return new PayrollPreviewDTO
        {
            Frequency = frequency,
            PeriodName = PeriodName(frequency, start, end, number),
            StartDate = start,
            EndDate = end,
            //Ningun dia se paga dos veces
            AlreadyGenerated = await _context.PayrollPeriods.AnyAsync(period =>
                period.CorporationId == corporationId && period.StartDate <= end && period.EndDate >= start),
            Lines = lines,
            Total = lines.Sum(line => line.Amount)
        };
    }

    private string PeriodName(PayrollFrequency frequency, DateTime start, DateTime end, int number)
    {
        return frequency switch
        {
            PayrollFrequency.Weekly => $"{_localizer[nameof(Resource.Payroll_Week)]} {number} · {end:MMMM yyyy}",
            PayrollFrequency.Biweekly => $"{_localizer[nameof(Resource.Payroll_Fortnight)]} {number} · {start:MMMM yyyy}",
            _ => $"{start:MMMM yyyy}"
        };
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

        List<Guid> detailIds = await _context.PayrollDetails
            .Where(detail => detail.PayrollPeriodId == id)
            .Select(detail => detail.PayrollDetailId)
            .ToListAsync();

        _context.PayrollPeriods.Remove(period);
        try
        {
            await _transaction.BeginTransactionAsync();
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            await _tickets.RemoveAsync(detailIds);

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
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
