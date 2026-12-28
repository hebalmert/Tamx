using Microsoft.Extensions.Localization;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.xLanguage.Resources;

namespace Tamx.xFiles.SignatureHelper;

//La factura se arma al momento de imprimir; no se guarda en ningun lado
public class InvoicePdfService : IInvoicePdfService
{
    private const double Margin = 45;
    private const double LogoSize = 62;
    private const double BottomLimit = 720;

    private static readonly XColor Navy = XColor.FromArgb(14, 42, 94);
    private static readonly XColor Gray = XColor.FromArgb(90, 103, 132);
    private static readonly XColor Line = XColor.FromArgb(213, 224, 242);

    private readonly IStringLocalizer _localizer;

    public InvoicePdfService(IStringLocalizer localizer)
    {
        _localizer = localizer;
    }

    public byte[] Create(InvoicePdfDTO model)
    {
        var document = new PdfDocument();
        XGraphics graphics = NewPage(document);
        double width = document.Pages[0].Width - (Margin * 2);
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);
        var bold = new XFont("Arial", 9.5, XFontStyle.Bold);

        double y = DrawLetterhead(graphics, model, width);
        y = DrawClient(graphics, model, y);
        y = DrawHeader(graphics, y, width);

        foreach (InvoiceLinePdfDTO line in model.Lines)
        {
            if (y > BottomLimit)
            {
                graphics.Dispose();
                graphics = NewPage(document);
                y = DrawHeader(graphics, Margin, width);
            }

            graphics.DrawString(line.Name, text, XBrushes.Black, new XRect(Margin + 8, y + 5, width * 0.44, 14), XStringFormats.TopLeft);
            Right(graphics, line.Quantity.ToString("#,##0.##"), text, width * 0.54, y);
            Right(graphics, line.Price.ToString("N2"), text, width * 0.70, y);
            Right(graphics, line.Tax.ToString("N2"), text, width * 0.84, y);
            Right(graphics, line.Total.ToString("N2"), bold, width - 8, y);
            y += 24;
            graphics.DrawLine(new XPen(Line, 1), Margin, y, Margin + width, y);
        }

        if (y > BottomLimit - 110)
        {
            graphics.Dispose();
            graphics = NewPage(document);
            y = Margin;
        }

        DrawTotals(graphics, model, y + 22, width);
        graphics.Dispose();

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    private static XGraphics NewPage(PdfDocument document)
    {
        PdfPage page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.Letter;
        return XGraphics.FromPdfPage(page);
    }

    private static void Right(XGraphics graphics, string value, XFont font, double right, double y)
    {
        graphics.DrawString(value, font, XBrushes.Black, new XRect(Margin, y + 5, right, 14), XStringFormats.TopRight);
    }

    //Membrete: logo y datos del taller a la izquierda, numero de factura a la derecha
    private double DrawLetterhead(XGraphics graphics, InvoicePdfDTO model, double width)
    {
        var name = new XFont("Arial", 15, XFontStyle.Bold);
        var small = new XFont("Arial", 8.5, XFontStyle.Regular);
        var number = new XFont("Arial", 18, XFontStyle.Bold);
        var gray = new XSolidBrush(Gray);

        double x = Margin;
        if (DrawLogo(graphics, model.Logo)) x += LogoSize + 12;

        double y = Margin;
        graphics.DrawString(model.CorporationName, name, XBrushes.Black, new XRect(x, y, width, 18), XStringFormats.TopLeft);
        y += 20;

        foreach (string line in new[]
                 {
                     Label(nameof(Resource.Document), model.CorporationDocument),
                     model.CorporationAddress ?? string.Empty,
                     Label(nameof(Resource.Phone), model.CorporationPhone)
                 })
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            graphics.DrawString(line, small, gray, new XRect(x, y, width, 11), XStringFormats.TopLeft);
            y += 12;
        }

        graphics.DrawString(model.Number, number, new XSolidBrush(Navy), new XRect(Margin, Margin, width, 22), XStringFormats.TopRight);
        graphics.DrawString(_localizer[nameof(Resource.Invoice_Title)], small, gray, new XRect(Margin, Margin + 26, width, 11), XStringFormats.TopRight);

        y = Math.Max(y, Margin + LogoSize) + 10;
        graphics.DrawLine(new XPen(Navy, 2.5), Margin, y, Margin + width, y);

        return y + 20;
    }

    //Sin logo (o con un formato no soportado) la factura sale igual
    private static bool DrawLogo(XGraphics graphics, byte[]? logo)
    {
        if (logo == null || logo.Length == 0) return false;

        try
        {
            using XImage image = XImage.FromStream(() => new MemoryStream(logo));
            double scale = Math.Min(LogoSize / image.PixelWidth, LogoSize / image.PixelHeight);
            graphics.DrawImage(image, Margin, Margin, image.PixelWidth * scale, image.PixelHeight * scale);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private double DrawClient(XGraphics graphics, InvoicePdfDTO model, double y)
    {
        var label = new XFont("Arial", 9.5, XFontStyle.Bold);
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);

        var rows = new (string Key, string? Value)[]
        {
            (nameof(Resource.Inv_Date), model.Date.ToString("g")),
            (nameof(Resource.Client), model.ClientName),
            (nameof(Resource.Document), model.ClientDocument),
            (nameof(Resource.Invoice_Vehicle), model.Vehicle),
            (nameof(Resource.WorkOrder_Number), model.WorkOrderNumber.ToString())
        };

        foreach (var row in rows)
        {
            graphics.DrawString(_localizer[row.Key], label, new XSolidBrush(Gray), Margin, y);
            graphics.DrawString(row.Value ?? string.Empty, text, XBrushes.Black, Margin + 120, y);
            y += 18;
        }

        return y + 8;
    }

    private double DrawHeader(XGraphics graphics, double y, double width)
    {
        var header = new XFont("Arial", 8.5, XFontStyle.Bold);

        graphics.DrawRectangle(new XSolidBrush(Navy), Margin, y, width, 22);
        graphics.DrawString(_localizer[nameof(Resource.Description)], header, XBrushes.White, Margin + 8, y + 14);

        foreach (var column in new (string Key, double Right)[]
                 {
                     (nameof(Resource.WorkOrder_Quantity), width * 0.54),
                     (nameof(Resource.Price), width * 0.70),
                     (nameof(Resource.Tax), width * 0.84),
                     (nameof(Resource.WorkOrder_Total), width - 8)
                 })
        {
            graphics.DrawString(_localizer[column.Key], header, XBrushes.White, new XRect(Margin, y, column.Right, 22), XStringFormats.CenterRight);
        }

        return y + 22;
    }

    private void DrawTotals(XGraphics graphics, InvoicePdfDTO model, double y, double width)
    {
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);
        var total = new XFont("Arial", 13, XFontStyle.Bold);
        double x = Margin + width - 210;

        foreach (var row in new (string Key, decimal Value, XFont Font)[]
                 {
                     (nameof(Resource.Invoice_SubTotal), model.SubTotal, text),
                     (nameof(Resource.Tax), model.Tax, text),
                     (nameof(Resource.WorkOrder_Total), model.Total, total),
                     (nameof(Resource.Invoice_Paid), model.Paid, text),
                     (nameof(Resource.Invoice_Balance), model.Balance, total)
                 })
        {
            graphics.DrawString(_localizer[row.Key], row.Font, XBrushes.Black, new XRect(x, y, 200, 16), XStringFormats.TopLeft);
            graphics.DrawString(row.Value.ToString("N2"), row.Font, XBrushes.Black, new XRect(x, y, 202, 16), XStringFormats.TopRight);
            y += 19;
        }
    }

    private string Label(string key, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $"{_localizer[key]}: {value}";
    }
}
