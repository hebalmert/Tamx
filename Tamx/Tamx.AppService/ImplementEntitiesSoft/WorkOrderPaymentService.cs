using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class WorkOrderPaymentService : IWorkOrderPaymentService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;

    public WorkOrderPaymentService(DataContext context, ITransactionManager transaction, IUserHelper users, HttpErrorHandler errors)
    {
        _context = context;
        _transaction = transaction;
        _users = users;
        _errors = errors;
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderPayment>>> GetAsync(Guid workOrderId, string username)
    {
        try
        {
            User? user = await GetUserAsync(username);
            if (user == null) return Fail<IEnumerable<WorkOrderPayment>>("No se pudo validar la corporacion del usuario.");

            List<WorkOrderPayment> payments = await _context.WorkOrderPayments.AsNoTracking()
                .Where(item => item.WorkOrderId == workOrderId && item.CorporationId == user.CorporationId)
                .OrderBy(item => item.DateCreated)
                .ToListAsync();

            return Success<IEnumerable<WorkOrderPayment>>(payments);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderPayment>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderPayment>> AddAsync(WorkOrderPayment model, string username)
    {
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<WorkOrderPayment>("No se pudo validar la corporacion del usuario.");

        if (model.Amount <= 0) return Fail<WorkOrderPayment>("El abono debe ser mayor que cero.");

        // La orden debe existir y estar ABIERTA (no cerrada ni cancelada).
        WorkOrder? order = await _context.WorkOrders.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkOrderId == model.WorkOrderId && item.CorporationId == user.CorporationId);
        if (order == null) return Fail<WorkOrderPayment>("La orden de trabajo no existe.");
        if (order.Status == WorkOrderStatus.Done || order.Status == WorkOrderStatus.Cancelled)
            return Fail<WorkOrderPayment>("No se pueden registrar abonos en una orden cerrada o cancelada.");

        // El total de abonos no puede superar el total de la orden.
        decimal abonado = await _context.WorkOrderPayments
            .Where(item => item.WorkOrderId == model.WorkOrderId && item.CorporationId == user.CorporationId)
            .SumAsync(item => (decimal?)item.Amount) ?? 0;
        if (abonado + model.Amount > order.Total)
            return Fail<WorkOrderPayment>($"El abono supera el saldo de la orden. Total: {order.Total:N2}; abonado: {abonado:N2}.");

        await _transaction.BeginTransactionAsync();
        try
        {
            model.WorkOrderPaymentId = Guid.Empty;
            model.DateCreated = DateTime.UtcNow;
            model.CorporationId = user.CorporationId!.Value;
            model.UserId = user.Id;
            model.RegisteredByName = $"{user.FirstName} {user.LastName}".Trim();

            _context.WorkOrderPayments.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<WorkOrderPayment>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        User? user = await GetUserAsync(username);
        if (user == null) return Fail<bool>("No se pudo validar la corporacion del usuario.");

        WorkOrderPayment? payment = await _context.WorkOrderPayments
            .Include(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderPaymentId == id && item.CorporationId == user.CorporationId);
        if (payment == null) return Fail<bool>("El abono no existe.");

        // Solo se puede borrar un abono mientras la orden siga abierta.
        if (payment.WorkOrder != null && (payment.WorkOrder.Status == WorkOrderStatus.Done || payment.WorkOrder.Status == WorkOrderStatus.Cancelled))
            return Fail<bool>("No se puede eliminar un abono de una orden cerrada o cancelada.");

        await _transaction.BeginTransactionAsync();
        try
        {
            _context.WorkOrderPayments.Remove(payment);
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

    private async Task<User?> GetUserAsync(string username)
    {
        User? user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
    private static ActionResponse<T> Fail<T>(string message) => new() { WasSuccess = false, Message = message };
}
