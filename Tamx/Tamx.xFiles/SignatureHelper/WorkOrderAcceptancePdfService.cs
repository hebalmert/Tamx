using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesSoftDTO;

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
        //La firma se estampa en una posicion fija, justo encima de esta linea
        y = Math.Max(y + 70, 645);
        graphics.DrawLine(XPens.Black, 160, y, 400, y);
        graphics.DrawString("Firma de aceptación del cliente", text, XBrushes.Black, new XRect(160, y + 5, 240, 18), XStringFormats.TopCenter);

        AddEntryPhotos(document, model);
        AddWorkPhotos(document, model);

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    //Antes y despues de cada servicio: tres filas por pagina
    private static void AddWorkPhotos(PdfDocument document, WorkOrderAcceptancePdfDTO model)
    {
        var heading = new XFont("Arial", 11, XFontStyle.Bold);
        var text = new XFont("Arial", 8, XFontStyle.Regular);
        const int rowsPerPage = 3;

        for (int first = 0; first < model.Work.Count; first += rowsPerPage)
        {
            PdfPage page = document.AddPage();
            page.Size = PdfSharpCore.PageSize.Letter;
            using var graphics = XGraphics.FromPdfPage(page);

            graphics.DrawString($"Trabajo realizado - Orden #{model.WorkOrderNumber}", heading, XBrushes.Black, 40, 45);

            for (int row = 0; row < rowsPerPage && first + row < model.Work.Count; row++)
            {
                WorkOrderAcceptanceWorkDTO work = model.Work[first + row];
                double y = 70 + row * 230;

                graphics.DrawString(work.Service, heading, XBrushes.Black, 40, y);
                DrawWorkPhoto(graphics, text, work.Before, "Antes", 40, y + 10);
                DrawWorkPhoto(graphics, text, work.After, "Después", 316, y + 10);
            }
        }
    }

    private static void DrawWorkPhoto(XGraphics graphics, XFont text, byte[]? content, string caption, double x, double y)
    {
        const double cellWidth = 256;
        const double cellHeight = 192;

        if (content == null) return;

        using XImage image = XImage.FromStream(() => new MemoryStream(content));
        double scale = Math.Min(cellWidth / image.PixelWidth, cellHeight / image.PixelHeight);
        graphics.DrawImage(image, x, y, image.PixelWidth * scale, image.PixelHeight * scale);
        graphics.DrawString(caption, text, XBrushes.Black, x, y + cellHeight + 11);
    }

    //Paginas finales con la forma en que entro el vehiculo: seis fotos por pagina
    private static void AddEntryPhotos(PdfDocument document, WorkOrderAcceptancePdfDTO model)
    {
        if (model.Photos.Count == 0 && string.IsNullOrWhiteSpace(model.DamageNotes)) return;

        var heading = new XFont("Arial", 11, XFontStyle.Bold);
        var text = new XFont("Arial", 8, XFontStyle.Regular);
        string[] fuel = ["E", "1/4", "1/2", "3/4", "F"];
        const double cellWidth = 256;
        const double cellHeight = 192;
        int index = 0;

        do
        {
            PdfPage page = document.AddPage();
            page.Size = PdfSharpCore.PageSize.Letter;
            using var graphics = XGraphics.FromPdfPage(page);

            graphics.DrawString($"Estado de ingreso - Orden #{model.WorkOrderNumber}", heading, XBrushes.Black, 40, 45);

            if (index == 0)
            {
                string level = model.FuelLevel is >= 0 and <= 4 ? fuel[model.FuelLevel.Value] : "-";
                graphics.DrawString($"Kilometraje: {model.Mileage?.ToString("N0") ?? "-"}     Combustible: {level}", text, XBrushes.Black, 40, 62);
                graphics.DrawString("Daños visibles:", text, XBrushes.Black, 40, 76);
                var formatter = new PdfSharpCore.Drawing.Layout.XTextFormatter(graphics);
                formatter.DrawString(model.DamageNotes ?? "-", text, XBrushes.Black, new XRect(40, 80, page.Width - 80, 45));
            }

            for (int cell = 0; cell < 6 && index < model.Photos.Count; cell++, index++)
            {
                WorkOrderAcceptancePhotoDTO photo = model.Photos[index];
                double x = 40 + (cell % 2) * (cellWidth + 20);
                double y = 135 + (cell / 2) * (cellHeight + 30);

                using XImage image = XImage.FromStream(() => new MemoryStream(photo.Content));
                double scale = Math.Min(cellWidth / image.PixelWidth, cellHeight / image.PixelHeight);
                graphics.DrawImage(image, x, y, image.PixelWidth * scale, image.PixelHeight * scale);
                graphics.DrawString($"{photo.Label} - {photo.DateCreated:dd/MM/yyyy HH:mm} UTC", text, XBrushes.Black, x, y + cellHeight + 11);
            }
        }
        while (index < model.Photos.Count);
    }
}
