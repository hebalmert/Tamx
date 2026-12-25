using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesBilling;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesPayment;
using Tamx.Domain.EntitiesTechnical;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Tamx.AppService.ImplementBilling;

public class BillingService : IBillingService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserHelper _users;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly IRegisterService _registerService;

    public BillingService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IRegisterService registerService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _registerService = registerService;
    }

    public async Task<ActionResponse<IEnumerable<Sell>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<Sell>>(nameof(Resource.Generic_AuthIdFail));
            }

            var query = _context.Sells
                .AsNoTracking()
                .Where(item => item.CorporationId == user.CorporationId);

            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(item =>
                    item.InvoiceNumber!.Contains(filter)
                    || item.WorkOrderNumber.ToString().Contains(filter)
                    || item.ClientName.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<Sell> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .ToListAsync();

            return Success<IEnumerable<Sell>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Sell>>(exception);
        }
    }

    public async Task<ActionResponse<Sell>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<Sell>(nameof(Resource.Generic_AuthIdFail));
            }

            Sell? result = await _context.Sells
                .AsNoTracking()
                .Include(item => item.SellDetails)
                .Include(item => item.CxCBills)
                .FirstOrDefaultAsync(item =>
                    item.SellId == id
                    && item.CorporationId == user.CorporationId);

            return result == null
                ? Fail<Sell>(nameof(Resource.Generic_IdNotFound))
                : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Sell>(exception);
        }
    }

    public async Task<ActionResponse<Sell>> CreateFromWorkOrderAsync(
        WorkOrder order,
        User user)
    {
        try
        {
            bool alreadyExists = await _context.Sells.AnyAsync(item =>
                item.WorkOrderId == order.WorkOrderId
                && item.CorporationId == user.CorporationId);

            if (alreadyExists)
            {
                return Fail<Sell>(nameof(Resource.Generic_InvalidModel));
            }

            WorkOrder? source = await _context.WorkOrders
                .Include(item => item.Client)
                .Include(item => item.Vehicle)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.ServiceClient)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.Product)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.Parts!)
                        .ThenInclude(item => item.Product)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.Technician)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == order.WorkOrderId
                    && item.CorporationId == user.CorporationId);

            if (source?.Client == null
                || source.Vehicle == null
                || source.Details == null
                || source.Details.Count == 0)
            {
                return Fail<Sell>(nameof(Resource.Generic_InvalidModel));
            }

            ActionResponse<List<CxPBill>> technicianPayablesResponse =
                await CreateTechnicianPayablesAsync(source, user);

            if (!technicianPayablesResponse.WasSuccess)
            {
                return new ActionResponse<Sell>
                {
                    WasSuccess = false,
                    Message = technicianPayablesResponse.Message
                };
            }

            DateTime utcNow = DateTime.UtcNow;
            string registeredByName = $"{user.FirstName} {user.LastName}".Trim();
            var details = source.Details
                .SelectMany(CreateSellDetails)
                .ToList();
            decimal subTotal = details.Sum(item => item.SubTotal);
            decimal totalTax = details.Sum(item => item.TotalTax);
            decimal total = details.Sum(item => item.Total);
            int invoiceNumber = await _registerService.GetNextNumberAsync(
                RegisterNumberType.Invoice,
                user.CorporationId!.Value);
            int accountReceivableNumber = await _registerService.GetNextNumberAsync(
                RegisterNumberType.AccountReceivable,
                user.CorporationId.Value);

            var sell = new Sell
            {
                DateCreated = utcNow,
                InvoiceNumber = $"FA-{invoiceNumber:0000000}",
                WorkOrderId = source.WorkOrderId,
                WorkOrderNumber = source.WorkOrderNumber,
                ClientId = source.ClientId,
                VehicleId = source.VehicleId,
                ClientName = GetClientName(source.Client),
                VehicleName = $"{source.Vehicle.Plate} - {source.Vehicle.Brand} {source.Vehicle.Model}".Trim(),
                ClientDocument = source.Client.Document,
                ClientAddress = source.Client.Address,
                SubTotal = subTotal,
                TotalTax = totalTax,
                Total = total,
                CorporationId = user.CorporationId!.Value,
                UserId = user.Id,
                RegisteredByName = registeredByName,
                SellDetails = details
            };

            var bill = new CxCBill
            {
                DateCreated = utcNow,
                CollectionNumber = $"CXC-{accountReceivableNumber:0000000}",
                ClientId = source.ClientId,
                ClientName = sell.ClientName,
                Description = $"Work order #{source.WorkOrderNumber}",
                Total = total,
                Balance = total,
                CorporationId = user.CorporationId.Value,
                UserId = user.Id,
                RegisteredByName = registeredByName
            };

            // Abonos registrados sobre la orden ABIERTA: se aplican a la cuenta por cobrar
            // (el saldo nace = Total - abonos) y quedan en el historial de pagos del cliente.
            List<WorkOrderPayment> abonos = await _context.WorkOrderPayments
                .Where(item => item.WorkOrderId == source.WorkOrderId && item.CorporationId == user.CorporationId.Value)
                .OrderBy(item => item.DateCreated)
                .ToListAsync();

            if (abonos.Count > 0)
            {
                var billDetails = new List<CxCBillDetail>();
                decimal running = total;

                foreach (WorkOrderPayment abono in abonos)
                {
                    decimal previous = running;
                    running -= abono.Amount;

                    billDetails.Add(new CxCBillDetail
                    {
                        DateCreated = abono.DateCreated,
                        PaymentMethod = abono.PaymentMethod,
                        Reference = abono.Reference,
                        Comment = "Abono registrado durante la orden de trabajo.",
                        PreviousBalance = previous,
                        PaymentAmount = abono.Amount,
                        DiscountAmount = 0,
                        RemainingBalance = running < 0 ? 0 : running,
                        CorporationId = bill.CorporationId,
                        UserId = abono.UserId,
                        RegisteredByName = abono.RegisteredByName
                    });
                }

                bill.CxCBillDetails = billDetails;
                bill.Balance = running < 0 ? 0 : running;

                if (bill.Balance <= 0)
                {
                    bill.Paid = true;
                    bill.DatePaid = utcNow;
                }
            }

            sell.CxCBills = [bill];
            _context.Sells.Add(sell);

            if (technicianPayablesResponse.Result?.Count > 0)
            {
                _context.CxPBills.AddRange(technicianPayablesResponse.Result);
            }

            return Success(sell);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<Sell>(exception);
        }
    }

    private IEnumerable<SellDetail> CreateSellDetails(WorkOrderDetail source)
    {
        decimal subTotal = decimal.Round(source.Quantity * source.UnitPrice, 2);
        decimal unitTax = decimal.Round(source.UnitPrice * source.TaxRate / 100, 2);
        decimal totalTax = decimal.Round(source.Quantity * unitTax, 2);

        yield return new SellDetail
        {
            WorkOrderDetailId = source.WorkOrderDetailId,
            DetailType = SellDetailType.Service,
            ServiceCode = source.ServiceClient?.ExternalCode,
            ServiceName = source.ServiceClient?.ServiceName ?? string.Empty,
            Instructions = source.Instructions,
            Quantity = source.Quantity,
            TaxId = source.ServiceClient?.TaxId,
            TaxRate = source.TaxRate,
            UnitPrice = source.UnitPrice,
            UnitTaxAmount = unitTax,
            UnitTotal = source.UnitPrice + unitTax,
            SubTotal = subTotal,
            TotalTax = totalTax,
            Total = subTotal + totalTax,
            CorporationId = source.CorporationId
        };

        foreach (WorkOrderDetailPart part in source.Parts ?? [])
        {
            decimal productSubTotal = decimal.Round(part.Quantity * part.UnitPrice, 2);
            decimal productUnitTax = decimal.Round(part.UnitPrice * part.TaxRate / 100, 2);
            decimal productTotalTax = decimal.Round(part.Quantity * productUnitTax, 2);

            yield return new SellDetail
            {
                WorkOrderDetailId = source.WorkOrderDetailId,
                WorkOrderDetailPartId = part.WorkOrderDetailPartId,
                DetailType = SellDetailType.SparePart,
                ServiceName = "Repuesto",
                ProductName = part.Product?.Name,
                Quantity = part.Quantity,
                TaxId = part.Product?.TaxId,
                TaxRate = part.TaxRate,
                UnitPrice = part.UnitPrice,
                UnitTaxAmount = productUnitTax,
                UnitTotal = part.UnitPrice + productUnitTax,
                SubTotal = productSubTotal,
                TotalTax = productTotalTax,
                Total = productSubTotal + productTotalTax,
                CorporationId = source.CorporationId
            };
        }

        if (source.Parts?.Count > 0 || !source.ProductId.HasValue)
            yield break;

        decimal legacySubTotal = decimal.Round(source.ProductQuantity * source.ProductUnitPrice, 2);
        decimal legacyUnitTax = decimal.Round(source.ProductUnitPrice * source.ProductTaxRate / 100, 2);
        decimal legacyTotalTax = decimal.Round(source.ProductQuantity * legacyUnitTax, 2);
        yield return new SellDetail
        {
            WorkOrderDetailId = source.WorkOrderDetailId,
            DetailType = SellDetailType.SparePart,
            ServiceName = "Repuesto",
            ProductName = source.Product?.Name,
            Quantity = source.ProductQuantity,
            TaxId = source.Product?.TaxId,
            TaxRate = source.ProductTaxRate,
            UnitPrice = source.ProductUnitPrice,
            UnitTaxAmount = legacyUnitTax,
            UnitTotal = source.ProductUnitPrice + legacyUnitTax,
            SubTotal = legacySubTotal,
            TotalTax = legacyTotalTax,
            Total = legacySubTotal + legacyTotalTax,
            CorporationId = source.CorporationId
        };
    }

    private async Task<ActionResponse<List<CxPBill>>> CreateTechnicianPayablesAsync(
        WorkOrder source,
        User user)
    {
        List<WorkOrderDetail> details = source.Details?.ToList() ?? [];

        if (details.Any(item => !item.TechnicianId.HasValue))
        {
            return Fail<List<CxPBill>>(nameof(Resource.WorkOrder_AssignAllTechnicians));
        }

        List<Guid> technicianIds = details
            .Select(item => item.TechnicianId!.Value)
            .Distinct()
            .ToList();

        List<TecPaymentConfig> paymentConfigurations = await _context.TecPaymentConfigs
            .AsNoTracking()
            .Where(item =>
                item.CorporationId == user.CorporationId
                && item.Active
                && technicianIds.Contains(item.TechnicianId))
            .ToListAsync();

        if (paymentConfigurations.Count != technicianIds.Count)
        {
            return Fail<List<CxPBill>>(nameof(Resource.CxPBill_MissingPaymentConfiguration));
        }

        List<Guid> workOrderDetailIds = details
            .Select(item => item.WorkOrderDetailId)
            .ToList();

        bool payableAlreadyExists = await _context.CxPBills.AnyAsync(item =>
            workOrderDetailIds.Contains(item.WorkOrderDetailId));

        if (payableAlreadyExists)
        {
            return Fail<List<CxPBill>>(nameof(Resource.Generic_InvalidModel));
        }

        var configurationsByTechnician = paymentConfigurations
            .ToDictionary(item => item.TechnicianId);
        DateTime utcNow = DateTime.UtcNow;
        string registeredByName = $"{user.FirstName} {user.LastName}".Trim();
        var payables = new List<CxPBill>();

        foreach (WorkOrderDetail detail in details)
        {
            TecPaymentConfig configuration = configurationsByTechnician[
                detail.TechnicianId!.Value];

            // Monthly salaries are handled by the future payroll-period module,
            // not by each service closed in a work order.
            if (configuration.PaymentMethod == TecPaymentMethod.MonthlySalary)
            {
                continue;
            }

            decimal total = CalculateTechnicianPayment(detail, configuration);

            if (total <= 0)
            {
                return Fail<List<CxPBill>>(
                    nameof(Resource.CxPBill_InvalidPaymentConfiguration));
            }

            int paymentNumber = await _registerService.GetNextNumberAsync(
                RegisterNumberType.TechnicianPayment,
                user.CorporationId!.Value);

            payables.Add(new CxPBill
            {
                DateCreated = utcNow,
                PaymentOrderNumber = $"CXP-{paymentNumber:0000000}",
                WorkOrderId = source.WorkOrderId,
                WorkOrderNumber = source.WorkOrderNumber,
                WorkOrderDetailId = detail.WorkOrderDetailId,
                TechnicianId = detail.TechnicianId.Value,
                TechnicianName = $"{detail.Technician?.FirstName} {detail.Technician?.LastName}".Trim(),
                ServiceName = detail.ServiceClient?.ServiceName ?? string.Empty,
                TechnicianPaymentMethod = configuration.PaymentMethod,
                PaymentValue = configuration.PaymentValue,
                Quantity = detail.Quantity,
                Total = total,
                Balance = total,
                CorporationId = user.CorporationId.Value,
                UserId = user.Id,
                RegisteredByName = registeredByName
            });
        }

        return Success(payables);
    }

    private static decimal CalculateTechnicianPayment(
        WorkOrderDetail detail,
        TecPaymentConfig configuration)
    {
        decimal serviceAmount = decimal.Round(
            detail.UnitPrice * detail.Quantity,
            2);

        decimal payment = configuration.PaymentMethod switch
        {
            TecPaymentMethod.PercentagePerWork =>
                serviceAmount * configuration.PaymentValue / 100,
            TecPaymentMethod.FixedAmountPerWork =>
                detail.Quantity * configuration.PaymentValue,
            _ => 0
        };

        return decimal.Round(payment, 2);
    }

    private static string GetClientName(Domain.EntitiesPersonas.Client client)
    {
        return string.IsNullOrWhiteSpace(client.BusinessName)
            ? $"{client.FirstName} {client.LastName}".Trim()
            : client.BusinessName;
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
