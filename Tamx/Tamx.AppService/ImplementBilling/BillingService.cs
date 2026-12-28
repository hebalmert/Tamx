using Tamx.AppInfra;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xFiles.SignatureHelper;
using Microsoft.Extensions.Options;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesBilling;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesBilling;
using Tamx.Domain.EntitiesSoft;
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
    private readonly IFileStorage _files;
    private readonly ImgSetting _images;
    private readonly IInvoicePdfService _pdf;

    public BillingService(
        DataContext context,
        IHttpContextAccessor httpContextAccessor,
        IUserHelper users,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IRegisterService registerService,
        IFileStorage files,
        IOptions<ImgSetting> images,
        IInvoicePdfService pdf)
    {
        _files = files;
        _images = images.Value;
        _pdf = pdf;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
        _errors = errors;
        _localizer = localizer;
        _registerService = registerService;
    }

    public async Task<ActionResponse<IEnumerable<SellListDTO>>> GetAsync(
        PaginationDTO pagination,
        string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<IEnumerable<SellListDTO>>(nameof(Resource.Generic_AuthIdFail));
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
                    || item.ClientName.Contains(filter)
                    || item.WorkOrder!.VehiclePlate!.Contains(filter));
            }

            await _httpContextAccessor.HttpContext!
                .InsertParameterPagination(query, pagination.RecordsNumber);

            List<SellListDTO> result = await query
                .OrderByDescending(item => item.DateCreated)
                .Paginate(pagination)
                .Select(item => new SellListDTO
                {
                    SellId = item.SellId,
                    DateCreated = item.DateCreated,
                    InvoiceNumber = item.InvoiceNumber,
                    WorkOrderNumber = item.WorkOrderNumber,
                    ClientName = item.ClientName,
                    VehicleName = item.VehicleName,
                    Plate = item.WorkOrder!.VehiclePlate ?? item.WorkOrder.Vehicle!.Plate,
                    Total = item.Total,
                    Paid = item.Paid,
                    Cancelled = item.Cancelled,
                    Balance = item.CxCBills!.Where(bill => !bill.Cancelled).Sum(bill => bill.Balance),
                    CxCBillId = item.CxCBills!
                        .Where(bill => !bill.Cancelled && bill.Balance > 0)
                        .Select(bill => (Guid?)bill.CxCBillId)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Success<IEnumerable<SellListDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<SellListDTO>>(exception);
        }
    }

    public async Task<ActionResponse<SellViewDTO>> GetAsync(Guid id, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<SellViewDTO>(nameof(Resource.Generic_AuthIdFail));
            }

            SellViewDTO? result = await GetViewAsync(id, user.CorporationId!.Value);

            return result == null
                ? Fail<SellViewDTO>(nameof(Resource.Generic_IdNotFound))
                : Success(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<SellViewDTO>(exception);
        }
    }

    //offsetMinutes es la diferencia del navegador con UTC
    public async Task<ActionResponse<byte[]>> GetPdfAsync(Guid id, int offsetMinutes, string username)
    {
        try
        {
            User? user = await GetCorporateUserAsync(username);

            if (user == null)
            {
                return Fail<byte[]>(nameof(Resource.Generic_AuthIdFail));
            }

            SellViewDTO? sell = await GetViewAsync(id, user.CorporationId!.Value);

            if (sell == null)
            {
                return Fail<byte[]>(nameof(Resource.Generic_IdNotFound));
            }

            var corporation = await _context.Corporations
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.CorporationId == user.CorporationId);

            return Success(_pdf.Create(new InvoicePdfDTO
            {
                CorporationName = corporation?.Name ?? string.Empty,
                CorporationDocument = corporation?.NroDocument,
                CorporationAddress = corporation?.Address,
                CorporationPhone = string.Join(" - ", new[] { corporation?.Phone, corporation?.Phone2 }.Where(phone => !string.IsNullOrWhiteSpace(phone))),
                Logo = await GetLogoAsync(corporation?.Imagen),
                Number = sell.InvoiceNumber ?? string.Empty,
                Date = sell.DateCreated.AddMinutes(offsetMinutes),
                WorkOrderNumber = sell.WorkOrderNumber,
                ClientName = sell.ClientName,
                ClientDocument = sell.ClientDocument,
                Vehicle = string.Join(" - ", new[] { sell.Plate, $"{sell.Brand} {sell.Model}".Trim() }.Where(part => !string.IsNullOrWhiteSpace(part))),
                Lines = sell.Lines
                    .Select(line => new InvoiceLinePdfDTO
                    {
                        Name = line.Name,
                        Quantity = line.Quantity,
                        Price = line.Price,
                        Tax = line.Tax,
                        Total = line.Total
                    })
                    .ToList(),
                SubTotal = sell.SubTotal,
                Tax = sell.TotalTax,
                Total = sell.Total,
                Paid = sell.Total - sell.Balance,
                Balance = sell.Balance
            }));
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<byte[]>(exception);
        }
    }

    private async Task<SellViewDTO?> GetViewAsync(Guid id, int corporationId)
    {
        SellViewDTO? view = await _context.Sells
            .AsNoTracking()
            .Where(item => item.SellId == id && item.CorporationId == corporationId)
            .Select(item => new SellViewDTO
            {
                SellId = item.SellId,
                DateCreated = item.DateCreated,
                InvoiceNumber = item.InvoiceNumber,
                WorkOrderNumber = item.WorkOrderNumber,
                ClientName = item.ClientName,
                ClientDocument = item.ClientDocument,
                VehicleName = item.VehicleName,
                Plate = item.WorkOrder!.VehiclePlate ?? item.WorkOrder.Vehicle!.Plate,
                Brand = item.WorkOrder.Vehicle!.Brand,
                Model = item.WorkOrder.Vehicle.Model,
                Year = item.WorkOrder.Vehicle.Year,
                Color = item.WorkOrder.Vehicle.Color,
                RegisteredByName = item.RegisteredByName,
                SubTotal = item.SubTotal,
                TotalTax = item.TotalTax,
                Total = item.Total,
                Paid = item.Paid,
                Cancelled = item.Cancelled,
                Balance = item.CxCBills!.Where(bill => !bill.Cancelled).Sum(bill => bill.Balance),
                CxCBillId = item.CxCBills!
                    .Where(bill => !bill.Cancelled && bill.Balance > 0)
                    .Select(bill => (Guid?)bill.CxCBillId)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (view == null) return null;

        //Servicios primero y despues los productos
        view.Lines = await _context.SellDetails
            .AsNoTracking()
            .Where(item => item.SellId == id && item.CorporationId == corporationId)
            .OrderBy(item => item.DetailType)
            .ThenBy(item => item.ServiceName)
            .ThenBy(item => item.ProductName)
            .Select(item => new SellLineDTO
            {
                IsPart = item.DetailType == SellDetailType.SparePart,
                Name = item.DetailType == SellDetailType.SparePart ? item.ProductName ?? item.ServiceName : item.ServiceName,
                Instructions = item.Instructions,
                Quantity = item.Quantity,
                Price = item.UnitPrice,
                Tax = item.TotalTax,
                Total = item.Total
            })
            .ToListAsync();

        return view;
    }

    //Si el logo no se puede leer, la factura sale sin el
    private async Task<byte[]?> GetLogoAsync(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        try
        {
            var file = await _files.GetFileBase64Async(fileName, _images.ImgCorporation);
            string? data = file?.Base64;

            return data == null ? null : Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
        }
        catch (Exception)
        {
            return null;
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
                .Include(item => item.Parts!)
                    .ThenInclude(item => item.Product)
                .Include(item => item.Details!)
                    .ThenInclude(item => item.Technician)
                .FirstOrDefaultAsync(item =>
                    item.WorkOrderId == order.WorkOrderId
                    && item.CorporationId == user.CorporationId);

            if (source?.Client == null
                || source.Vehicle == null
                || source.Details == null
                || (source.Details.Count == 0 && (source.Parts?.Count ?? 0) == 0))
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
                .Concat((source.Parts ?? []).Select(CreatePartSellDetail))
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
                VehicleName = source.VehicleLabel,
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

        if (!source.ProductId.HasValue)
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

    private SellDetail CreatePartSellDetail(WorkOrderDetailPart part)
    {
        decimal subTotal = decimal.Round(part.Quantity * part.UnitPrice, 2);
        decimal unitTax = decimal.Round(part.UnitPrice * part.TaxRate / 100, 2);
        decimal totalTax = decimal.Round(part.Quantity * unitTax, 2);

        return new SellDetail
        {
            WorkOrderDetailPartId = part.WorkOrderDetailPartId,
            DetailType = SellDetailType.SparePart,
            ServiceName = "Repuesto",
            ProductName = part.Product?.Name,
            Quantity = part.Quantity,
            TaxId = part.Product?.TaxId,
            TaxRate = part.TaxRate,
            UnitPrice = part.UnitPrice,
            UnitTaxAmount = unitTax,
            UnitTotal = part.UnitPrice + unitTax,
            SubTotal = subTotal,
            TotalTax = totalTax,
            Total = subTotal + totalTax,
            CorporationId = part.CorporationId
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
