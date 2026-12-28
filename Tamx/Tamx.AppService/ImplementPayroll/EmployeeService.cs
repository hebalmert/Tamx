using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePayroll;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPayroll;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementPayroll;

public class EmployeeService : IEmployeeService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public EmployeeService(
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

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

        var employees = await _context.Employees
            .AsNoTracking()
            .Where(employee => employee.CorporationId == user.CorporationId
                            && employee.Active)
            .OrderBy(employee => employee.FirstName)
            .ThenBy(employee => employee.LastName)
            .Select(employee => new GuidItemModel
            {
                Value = employee.EmployeeId,
                Name = employee.FirstName + " " + employee.LastName
            })
            .ToListAsync();

        employees.Insert(0, new GuidItemModel
        {
            Value = Guid.Empty,
            Name = "Seleccione un empleado"
        });

        return Success<IEnumerable<GuidItemModel>>(employees);
    }

    //Usuarios del taller que todavia no son empleados (se comparan por documento)
    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> SearchUsersAsync(string? filter, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));

            var query = AvailableUsers(user.CorporationId!.Value);

            if (!string.IsNullOrWhiteSpace(filter))
            {
                string text = filter.Trim();
                query = query.Where(item =>
                    (item.FirstName + " " + item.LastName).Contains(text)
                    || item.Nro_Document.Contains(text));
            }

            var result = await query
                .OrderBy(item => item.FirstName)
                .ThenBy(item => item.LastName)
                .Take(15)
                .Select(item => new GuidItemModel
                {
                    Value = item.UsuarioId,
                    Name = item.FirstName + " " + item.LastName + " - " + item.Nro_Document
                })
                .ToListAsync();

            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(exception);
        }
    }

    public async Task<ActionResponse<Employee>> GetFromUserAsync(Guid usuarioId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<Employee>(nameof(Resource.Generic_AuthIdFail));

            var result = await AvailableUsers(user.CorporationId!.Value)
                .Where(item => item.UsuarioId == usuarioId)
                .Select(item => new Employee
                {
                    FirstName = item.FirstName,
                    LastName = item.LastName,
                    Document = item.Nro_Document,
                    Position = item.Job,
                    Email = item.Email,
                    CodeCountry = item.CodeCountry,
                    CodeNumber = item.CodeNumber,
                    PhoneNumber = item.PhoneNumber
                })
                .FirstOrDefaultAsync();

            return result == null
                ? Fail<Employee>(nameof(Resource.Generic_IdNotFound))
                : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Employee>(exception);
        }
    }

    private IQueryable<Tamx.Domain.EntitesSoftSec.Usuario> AvailableUsers(int corporationId)
    {
        return _context.Usuarios
            .AsNoTracking()
            .Where(item => item.CorporationId == corporationId
                        && item.Active
                        && !_context.Employees.Any(employee => employee.CorporationId == corporationId
                                                            && employee.Document == item.Nro_Document));
    }

    public async Task<ActionResponse<IEnumerable<Employee>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<Employee>>(nameof(Resource.Generic_AuthIdFail));

            var query = _context.Employees
                .AsNoTracking()
                .Where(employee => employee.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(employee =>
                    EF.Functions.Like(employee.FirstName, $"%{filter}%")
                    || EF.Functions.Like(employee.LastName, $"%{filter}%")
                    || EF.Functions.Like(employee.Document, $"%{filter}%"));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            var employees = await query
                .OrderBy(employee => employee.FirstName)
                .ThenBy(employee => employee.LastName)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<Employee>>(employees);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Employee>>(exception);
        }
    }

    public async Task<ActionResponse<Employee>> GetAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<Employee>(nameof(Resource.Generic_AuthIdFail));

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.EmployeeId == id
                                      && item.CorporationId == user.CorporationId);

        return employee == null
            ? Fail<Employee>(nameof(Resource.Generic_IdNotFound))
            : Success(employee);
    }

    public async Task<ActionResponse<Employee>> AddAsync(Employee model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<Employee>(nameof(Resource.Generic_AuthIdFail));

        if (string.IsNullOrWhiteSpace(model.FirstName)
            || string.IsNullOrWhiteSpace(model.LastName)
            || string.IsNullOrWhiteSpace(model.Document)
            || model.MonthlySalary < 0)
        {
            return Fail<Employee>(nameof(Resource.Generic_InvalidModel));
        }

        model.EmployeeId = Guid.Empty;
        model.FirstName = model.FirstName.Trim();
        model.LastName = model.LastName.Trim();
        model.Document = model.Document.Trim();
        model.DateCreated = DateTime.Today;
        model.CorporationId = user.CorporationId!.Value;

        _context.Employees.Add(model);
        try
        {
            await _transaction.BeginTransactionAsync();
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Employee>(exception);
        }
    }

    public async Task<ActionResponse<Employee>> UpdateAsync(Employee model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<Employee>(nameof(Resource.Generic_AuthIdFail));

        if (string.IsNullOrWhiteSpace(model.FirstName)
            || string.IsNullOrWhiteSpace(model.LastName)
            || string.IsNullOrWhiteSpace(model.Document)
            || model.MonthlySalary < 0)
        {
            return Fail<Employee>(nameof(Resource.Generic_InvalidModel));
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(item => item.EmployeeId == model.EmployeeId
                                      && item.CorporationId == user.CorporationId);

        if (employee == null)
            return Fail<Employee>(nameof(Resource.Generic_IdNotFound));

        employee.FirstName = model.FirstName.Trim();
        employee.LastName = model.LastName.Trim();
        employee.Document = model.Document.Trim();
        employee.Position = model.Position;
        employee.Email = model.Email?.Trim();
        employee.CodeCountry = model.CodeCountry?.Trim();
        employee.CodeNumber = model.CodeNumber?.Trim();
        employee.PhoneNumber = model.PhoneNumber?.Trim();
        employee.MonthlySalary = model.MonthlySalary;
        employee.Active = model.Active;

        try
        {
            await _transaction.BeginTransactionAsync();
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(employee);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Employee>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

        var employee = await _context.Employees
            .FirstOrDefaultAsync(item => item.EmployeeId == id
                                      && item.CorporationId == user.CorporationId);

        if (employee == null)
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        _context.Employees.Remove(employee);
        try
        {
            await _transaction.BeginTransactionAsync();
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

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
