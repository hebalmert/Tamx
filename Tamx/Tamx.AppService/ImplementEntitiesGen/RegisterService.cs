using System.Data;
using System.Data.Common;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementEntitiesGen;

public class RegisterService : IRegisterService
{
    private readonly DataContext _context;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public RegisterService(
        DataContext context,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _users = users;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<Register>> GetAsync(string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail(nameof(Resource.Generic_AuthIdFail));
            }

            Register? register = await _context.Registers
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.CorporationId == user.CorporationId);

            return register == null
                ? Fail(nameof(Resource.Generic_IdNotFound))
                : Success(register);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Register>(exception);
        }
    }

    public async Task<int> GetNextNumberAsync(
        RegisterNumberType numberType,
        int corporationId)
    {
        string columnName = GetColumnName(numberType);
        DbConnection connection = _context.Database.GetDbConnection();
        bool closeConnection = connection.State != ConnectionState.Open;

        if (closeConnection)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = $"""
                UPDATE [Registers]
                SET [{columnName}] = [{columnName}] + 1
                OUTPUT INSERTED.[{columnName}]
                WHERE [CorporationId] = @corporationId;
                """;

            IDbContextTransaction? transaction = _context.Database.CurrentTransaction;
            if (transaction != null)
            {
                command.Transaction = transaction.GetDbTransaction();
            }

            DbParameter corporationParameter = command.CreateParameter();
            corporationParameter.ParameterName = "@corporationId";
            corporationParameter.Value = corporationId;
            command.Parameters.Add(corporationParameter);

            object? result = await command.ExecuteScalarAsync();

            if (result == null || result == DBNull.Value)
            {
                throw new InvalidOperationException(
                    _localizer[nameof(Resource.Generic_IdNotFound)]);
            }

            return Convert.ToInt32(result);
        }
        finally
        {
            if (closeConnection)
            {
                await connection.CloseAsync();
            }
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);

        return user?.CorporationId == null
            ? null
            : user;
    }

    private static string GetColumnName(RegisterNumberType numberType)
    {
        return numberType switch
        {
            RegisterNumberType.WorkOrder => nameof(Register.WorkOrders),
            RegisterNumberType.Invoice => nameof(Register.Invoices),
            RegisterNumberType.AccountReceivable => nameof(Register.AccountsReceivable),
            RegisterNumberType.ClientPayment => nameof(Register.ClientPayments),
            RegisterNumberType.TechnicianPayment => nameof(Register.TechnicianPayments),
            RegisterNumberType.Transfer => nameof(Register.Transfers),
            RegisterNumberType.StockRemoval => nameof(Register.StockRemovals),
            _ => throw new ArgumentOutOfRangeException(nameof(numberType), numberType, null)
        };
    }

    private ActionResponse<Register> Fail(string resourceKey)
    {
        return new ActionResponse<Register>
        {
            WasSuccess = false,
            Message = _localizer[resourceKey]
        };
    }

    private static ActionResponse<Register> Success(Register register)
    {
        return new ActionResponse<Register>
        {
            WasSuccess = true,
            Result = register
        };
    }
}
