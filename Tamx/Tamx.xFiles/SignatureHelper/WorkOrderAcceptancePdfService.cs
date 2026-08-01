using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesDentDTO;

namespace Tamx.xFiles.SignatureHelper;

public class WorkOrderAcceptancePdfService : IWorkOrderAcceptancePdfService
{
    public byte[] Create(WorkOrderAcceptancePdfDTO model)
    {
        var document = new PdfDocument();
        PdfPage page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.Letter;
        var graphics = XGraphics.FromPdfPage(page);
        var title = new XFont("Arial", 16, XFontStyle.Bold);
        var heading = new XFont("Arial", 10, XFontStyle.Bold);
        var text = new XFont("Arial", 9, XFontStyle.Regular);
        double y = 45;

        graphics.DrawString(model.CorporationName, title, XBrushes.Black, new XRect(40, y, page.Width - 80, 24), XStringFormats.TopCenter);
        y += 32;
        graphics.DrawString("ACEPTACIÓN DE SERVICIO", heading, XBrushes.Black, new XRect(40, y, page.Width - 80, 18), XStringFormats.TopCenter);
        y += 30;
        graphics.DrawString($"Orden: #{model.WorkOrderNumber}     Fecha: {model.ServiceDate:dd/MM/yyyy HH:mm}", text, XBrushes.Black, 40, y);
        y += 20;
        graphics.DrawString($"Cliente: {model.ClientName}     Documento: {model.ClientDocument}", text, XBrushes.Black, 40, y);
        y += 16;
        graphics.DrawString($"Teléfono: {model.ClientPhone}     Vehículo: {model.Vehicle}", text, XBrushes.Black, 40, y);
        y += 28;
        graphics.DrawLine(XPens.Black, 40, y, page.Width - 40, y);
        y += 16;
        graphics.DrawString("Servicio", heading, XBrushes.Black, 45, y);
        graphics.DrawString("Cant.", heading, XBrushes.Black, 330, y);
        graphics.DrawString("P. Unit.", heading, XBrushes.Black, 390, y);
        graphics.DrawString("Total", heading, XBrushes.Black, 480, y);
        y += 10;
        graphics.DrawLine(XPens.Black, 40, y, page.Width - 40, y);
        y += 16;

        foreach (WorkOrderAcceptanceItemDTO item in model.Items)
        {
            graphics.DrawString(item.Description, text, XBrushes.Black, new XRect(45, y - 10, 270, 20), XStringFormats.TopLeft);
            graphics.DrawString(item.Quantity.ToString("N2"), text, XBrushes.Black, 330, y);
            graphics.DrawString(item.UnitPrice.ToString("N2"), text, XBrushes.Black, 390, y);
            graphics.DrawString(item.Total.ToString("N2"), text, XBrushes.Black, 480, y);
            y += 18;
        }

        y += 8;
        graphics.DrawLine(XPens.Black, 40, y, page.Width - 40, y);
        y += 18;
        graphics.DrawString($"Subtotal: {model.Subtotal:N2}", heading, XBrushes.Black, 390, y);
        y += 16;
        graphics.DrawString($"Impuestos: {model.Tax:N2}", heading, XBrushes.Black, 390, y);
        y += 16;
        graphics.DrawString($"Total del servicio: {model.Total:N2}", heading, XBrushes.Black, 390, y);
        y += 35;
        graphics.DrawString("Declaro haber recibido y aceptado los servicios y repuestos detallados en este documento.", text, XBrushes.Black, new XRect(40, y, page.Width - 80, 30), XStringFormats.TopLeft);
        y += 70;
        graphics.DrawLine(XPens.Black, 160, y, 400, y);
        graphics.DrawString("Firma de aceptación del cliente", text, XBrushes.Black, new XRect(160, y + 5, 240, 18), XStringFormats.TopCenter);

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }
}
