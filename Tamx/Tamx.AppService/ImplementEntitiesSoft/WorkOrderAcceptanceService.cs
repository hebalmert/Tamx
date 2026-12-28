using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.AppService.InterfacesEmails;
using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xFiles.SignatureHelper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class WorkOrderAcceptanceService : IWorkOrderAcceptanceService
{
    private readonly IDocumentMailService _mail; private readonly IStringLocalizer _localizer;
    private readonly DataContext _context; private readonly ITransactionManager _transaction; private readonly IUserHelper _users; private readonly IFileStorage _files; private readonly IWorkOrderAcceptancePdfService _pdf; private readonly ImgSetting _settings; private readonly HttpErrorHandler _errors;
    public WorkOrderAcceptanceService(DataContext context, ITransactionManager transaction, IUserHelper users, IFileStorage files, IWorkOrderAcceptancePdfService pdf, IOptions<ImgSetting> settings, HttpErrorHandler errors, IDocumentMailService mail, IStringLocalizer localizer) { _mail = mail; _localizer = localizer; _context = context; _transaction = transaction; _users = users; _files = files; _pdf = pdf; _settings = settings.Value; _errors = errors; }
    public async Task<ActionResponse<WorkOrderAcceptance>> GenerateAsync(Guid workOrderId, string username)
    {
        try
        {
            User? user = await _users.GetUserByUserNameAsync(username);
            if (user?.CorporationId == null) return Fail("Usuario sin corporación.");
            WorkOrder? order = await _context.WorkOrders
                .Include(x => x.Corporation)
                .Include(x => x.Client)
                .Include(x => x.Vehicle)
                .Include(x => x.Details!).ThenInclude(x => x.ServiceClient)
                .Include(x => x.Details!).ThenInclude(x => x.Product)
                .Include(x => x.Parts!).ThenInclude(x => x.Product)
                .FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId && x.CorporationId == user.CorporationId);
            if (order == null || order.Status != WorkOrderStatus.Done || order.Client == null || order.Vehicle == null) return Fail("La orden debe estar finalizada antes de generar su aceptación.");
            if (await _context.WorkOrderAcceptances.AnyAsync(x => x.WorkOrderId == workOrderId && x.CorporationId == user.CorporationId)) return Fail("La aceptación ya fue generada para esta orden.");
            List<WorkOrderAcceptanceItemDTO> items = [];
            decimal subtotal = 0;
            decimal tax = 0;

            foreach (WorkOrderDetail detail in order.Details ?? [])
            {
                AddItem(
                    items,
                    detail.ServiceClient?.ServiceName ?? "Servicio",
                    detail.Quantity,
                    detail.UnitPrice,
                    detail.TaxRate,
                    ref subtotal,
                    ref tax);

                // Las órdenes antiguas conservan un producto dentro del servicio
                if (detail.ProductId.HasValue)
                {
                    AddItem(
                        items,
                        detail.Product?.Name ?? "Repuesto",
                        detail.ProductQuantity,
                        detail.ProductUnitPrice,
                        detail.ProductTaxRate,
                        ref subtotal,
                        ref tax);
                }
            }

            foreach (WorkOrderDetailPart part in order.Parts ?? [])
            {
                AddItem(
                    items,
                    part.Product?.Name ?? "Repuesto",
                    part.Quantity,
                    part.UnitPrice,
                    part.TaxRate,
                    ref subtotal,
                    ref tax);
            }

            subtotal = Math.Round(subtotal, 2);
            tax = Math.Round(tax, 2);
            byte[] bytes = _pdf.Create(new WorkOrderAcceptancePdfDTO { CorporationName = order.Corporation?.Name ?? "TAMX", WorkOrderNumber = order.WorkOrderNumber, ServiceDate = order.CompletedDate ?? DateTime.UtcNow, ClientName = string.IsNullOrWhiteSpace(order.Client.BusinessName) ? $"{order.Client.FirstName} {order.Client.LastName}".Trim() : order.Client.BusinessName, ClientDocument = order.Client.Document, ClientPhone = order.Client.FullPhone, Vehicle = order.VehicleLabel, Notes = order.Notes, Items = items, Subtotal = subtotal, Tax = tax, Total = subtotal + tax, Mileage = order.Mileage, FuelLevel = order.FuelLevel, DamageNotes = order.DamageNotes, Photos = await GetEntryPhotosAsync(order), Work = await GetWorkPhotosAsync(order) });
            string fileName = $"acceptance-{order.CorporationId}-{order.WorkOrderNumber}-{Guid.NewGuid()}.pdf";
            await _files.SaveFileAsync(bytes, fileName, _settings.ContractConsent, fileName, "application/pdf");
            var acceptance = new WorkOrderAcceptance { WorkOrderId = order.WorkOrderId, FileName = fileName, GeneratedDate = DateTime.UtcNow, CorporationId = order.CorporationId };
            await _transaction.BeginTransactionAsync(); _context.WorkOrderAcceptances.Add(acceptance); await _transaction.SaveChangesAsync(); await _transaction.CommitTransactionAsync(); return new ActionResponse<WorkOrderAcceptance> { WasSuccess = true, Result = acceptance };
        }
        catch (Exception ex) { await _transaction.RollbackTransactionAsync(); return await _errors.HandleErrorAsync<WorkOrderAcceptance>(ex); }
    }
    public async Task<ActionResponse<byte[]>> GetDocumentAsync(Guid workOrderId, string username)
    {
        try
        {
            User? user = await _users.GetUserByUserNameAsync(username);
            if (user?.CorporationId == null) return new ActionResponse<byte[]> { WasSuccess = false, Message = "Usuario sin corporación." };
            WorkOrderAcceptance? acceptance = await _context.WorkOrderAcceptances.AsNoTracking().FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId && x.CorporationId == user.CorporationId);
            if (acceptance == null) return new ActionResponse<byte[]> { WasSuccess = false, Message = "La aceptación aún no ha sido generada." };
            var file = await _files.GetFileBase64Async(acceptance.FileName, _settings.ContractConsent);
            if (string.IsNullOrWhiteSpace(file?.Base64)) return new ActionResponse<byte[]> { WasSuccess = false, Message = "No se pudo abrir el documento." };
            return new ActionResponse<byte[]> { WasSuccess = true, Result = Convert.FromBase64String(file.Base64[(file.Base64.IndexOf(',') + 1)..]) };
        }
        catch (Exception ex) { return await _errors.HandleErrorAsync<byte[]>(ex); }
    }
    //Solo se envia el documento ya firmado
    public async Task<ActionResponse<bool>> SendAsync(Guid workOrderId, string username)
    {
        try
        {
            ActionResponse<byte[]> document = await GetDocumentAsync(workOrderId, username);
            if (!document.WasSuccess) return new ActionResponse<bool> { WasSuccess = false, Message = document.Message };

            var data = await _context.WorkOrderAcceptances
                .AsNoTracking()
                .Where(x => x.WorkOrderId == workOrderId && x.SignedDate != null)
                .Join(_context.WorkOrders, x => x.WorkOrderId, order => order.WorkOrderId, (x, order) => new
                {
                    order.CorporationId,
                    order.WorkOrderNumber,
                    order.Client!.Email,
                    order.Client.FirstName,
                    order.Client.LastName
                })
                .FirstOrDefaultAsync();

            if (data == null) return new ActionResponse<bool> { WasSuccess = false, Message = _localizer[nameof(Resource.Mail_NotSigned)] };

            return await _mail.SendPdfAsync(data.CorporationId, data.Email, $"{data.FirstName} {data.LastName}".Trim(),
                $"{_localizer[nameof(Resource.WorkOrder_Number)]} {data.WorkOrderNumber}", _localizer[nameof(Resource.Mail_OrderMessage)],
                $"orden-{data.WorkOrderNumber}.pdf", document.Result!);
        }
        catch (Exception ex) { return await _errors.HandleErrorAsync<bool>(ex); }
    }
    public async Task<ActionResponse<WorkOrderAcceptance>> SignAsync(Guid workOrderId, string signatureBase64, string username)
    {
        try
        {
            User? user = await _users.GetUserByUserNameAsync(username);
            if (user?.CorporationId == null || string.IsNullOrWhiteSpace(signatureBase64)) return Fail("Debe capturar la firma del cliente.");
            WorkOrderAcceptance? acceptance = await _context.WorkOrderAcceptances.FirstOrDefaultAsync(x => x.WorkOrderId == workOrderId && x.CorporationId == user.CorporationId);
            if (acceptance == null || acceptance.IsSigned) return Fail("La aceptación no existe o ya fue firmada.");
            var source = await _files.GetFileBase64Async(acceptance.FileName, _settings.ContractConsent);
            if (string.IsNullOrWhiteSpace(source?.Base64)) return Fail("No se encontró el PDF de aceptación.");
            string encodedPdf = source.Base64[(source.Base64.IndexOf(',') + 1)..];
            byte[] signedPdf = new PdfSignatureService().AddSignature(Convert.FromBase64String(encodedPdf), new PdfSignatureField { FieldName = "Signature", PageNumber = 1, PositionX = 160, PositionY = 585, Width = 240, Height = 60 }, signatureBase64);

            //El firmado reemplaza al original. Si la subida falla, la firma no queda registrada
            await _transaction.BeginTransactionAsync();
            acceptance.SignedDate = DateTime.UtcNow; acceptance.SignedByUserId = user.Id; acceptance.SignedByName = $"{user.FirstName} {user.LastName}".Trim();
            await _transaction.SaveChangesAsync();
            await _files.SaveFileAsync(signedPdf, acceptance.FileName, _settings.ContractConsent, acceptance.FileName, "application/pdf");
            await _transaction.CommitTransactionAsync();
            return new ActionResponse<WorkOrderAcceptance> { WasSuccess = true, Result = acceptance };
        }
        catch (Exception ex) { await _transaction.RollbackTransactionAsync(); return await _errors.HandleErrorAsync<WorkOrderAcceptance>(ex); }
    }
    private async Task<List<WorkOrderAcceptancePhotoDTO>> GetEntryPhotosAsync(WorkOrder order)
    {
        var photos = await _context.WorkOrderEntryPhotos
            .AsNoTracking()
            .Where(x => x.WorkOrderId == order.WorkOrderId && x.CorporationId == order.CorporationId)
            .OrderBy(x => x.View)
            .ThenBy(x => x.DateCreated)
            .ToListAsync();

        List<WorkOrderAcceptancePhotoDTO> result = [];

        foreach (WorkOrderEntryPhoto photo in photos)
        {
            var file = await _files.GetFileBase64Async(photo.Imagen, _settings.ImgDamages);
            if (string.IsNullOrWhiteSpace(file?.Base64)) continue;

            result.Add(new WorkOrderAcceptancePhotoDTO
            {
                Label = ViewName(photo.View),
                Content = Convert.FromBase64String(file.Base64[(file.Base64.IndexOf(',') + 1)..]),
                DateCreated = photo.DateCreated
            });
        }

        return result;
    }

    private async Task<List<WorkOrderAcceptanceWorkDTO>> GetWorkPhotosAsync(WorkOrder order)
    {
        List<Guid> detailIds = (order.Details ?? []).Select(x => x.WorkOrderDetailId).ToList();

        var images = await _context.WorkOrderDetailImages
            .AsNoTracking()
            .Where(x => detailIds.Contains(x.WorkOrderDetailId) && x.CorporationId == order.CorporationId)
            .OrderBy(x => x.DateCreated)
            .ToListAsync();

        List<WorkOrderAcceptanceWorkDTO> result = [];

        foreach (WorkOrderDetail detail in order.Details ?? [])
        {
            var before = images.Where(x => x.WorkOrderDetailId == detail.WorkOrderDetailId && x.ImageType == WorkOrderImageType.Before).ToList();
            var after = images.Where(x => x.WorkOrderDetailId == detail.WorkOrderDetailId && x.ImageType == WorkOrderImageType.After).ToList();

            for (int row = 0; row < Math.Max(before.Count, after.Count); row++)
            {
                result.Add(new WorkOrderAcceptanceWorkDTO
                {
                    Service = detail.ServiceClient?.ServiceName ?? "Servicio",
                    Before = await ReadImageAsync(before.ElementAtOrDefault(row)?.Imagen, _settings.ImgDamages),
                    After = await ReadImageAsync(after.ElementAtOrDefault(row)?.Imagen, _settings.ImgSpareParts)
                });
            }
        }

        return result;
    }

    private async Task<byte[]?> ReadImageAsync(string? name, string container)
    {
        var file = await _files.GetFileBase64Async(name, container);
        return string.IsNullOrWhiteSpace(file?.Base64)
            ? null
            : Convert.FromBase64String(file.Base64[(file.Base64.IndexOf(',') + 1)..]);
    }

    private static string ViewName(EntryPhotoView view) => view switch
    {
        EntryPhotoView.Front => "Frente",
        EntryPhotoView.Rear => "Atrás",
        EntryPhotoView.Left => "Lado izquierdo",
        EntryPhotoView.Right => "Lado derecho",
        EntryPhotoView.Dashboard => "Tablero",
        EntryPhotoView.Interior => "Interior",
        _ => "Daño"
    };

    private static void AddItem(List<WorkOrderAcceptanceItemDTO> items, string description, decimal quantity, decimal unitPrice, decimal taxRate, ref decimal subtotal, ref decimal tax)
    {
        decimal lineSubtotal = Math.Round(quantity * unitPrice, 2);
        decimal lineTax = Math.Round(lineSubtotal * taxRate / 100, 2);

        items.Add(new WorkOrderAcceptanceItemDTO
        {
            Description = description,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Total = lineSubtotal + lineTax
        });

        subtotal += lineSubtotal;
        tax += lineTax;
    }
    private static ActionResponse<WorkOrderAcceptance> Fail(string message) => new() { WasSuccess = false, Message = message };
}
