using Microsoft.Extensions.Localization;
using PdfSharpCore.Drawing;
using PdfSharpCore.Drawing.Layout;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.xLanguage.Resources;

namespace Tamx.xFiles.SignatureHelper;

public class InventoryVoucherPdfService : IInventoryVoucherPdfService
{
    private const double Margin = 45;
    private const double LogoSize = 62;

    private static readonly XColor Navy = XColor.FromArgb(14, 42, 94);
    private static readonly XColor Gray = XColor.FromArgb(90, 103, 132);
    private static readonly XColor Line = XColor.FromArgb(213, 224, 242);

    private readonly IStringLocalizer _localizer;

    public InventoryVoucherPdfService(IStringLocalizer localizer)
    {
        _localizer = localizer;
    }

    public byte[] Create(InventoryVoucherPdfDTO model)
    {
        var document = new PdfDocument();
        PdfPage page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.Letter;

        using var graphics = XGraphics.FromPdfPage(page);
        double width = page.Width - (Margin * 2);

        double y = DrawLetterhead(graphics, model, width);
        y = DrawDetails(graphics, model, y);
        y = DrawProduct(graphics, model, y, width);
        DrawReason(graphics, model, y, width);

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    //Membrete: logo y datos de la empresa a la izquierda, numero a la derecha
    private double DrawLetterhead(XGraphics graphics, InventoryVoucherPdfDTO model, double width)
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

        string title = _localizer[model.IsTransfer ? nameof(Resource.Inv_VoucherTransfer) : nameof(Resource.Inv_VoucherRemoval)];
        graphics.DrawString(model.Number, number, new XSolidBrush(Navy), new XRect(Margin, Margin, width, 22), XStringFormats.TopRight);
        graphics.DrawString(title, small, gray, new XRect(Margin, Margin + 26, width, 11), XStringFormats.TopRight);

        y = Math.Max(y, Margin + LogoSize) + 10;
        graphics.DrawLine(new XPen(Navy, 2.5), Margin, y, Margin + width, y);

        return y + 20;
    }

    //Sin logo (o con un formato no soportado) el comprobante sale igual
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

    private double DrawDetails(XGraphics graphics, InventoryVoucherPdfDTO model, double y)
    {
        var label = new XFont("Arial", 9.5, XFontStyle.Bold);
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);

        var rows = new List<(string Key, string? Value)>
        {
            (nameof(Resource.Inv_Date), model.Date.ToString("g")),
            (model.IsTransfer ? nameof(Resource.Inv_From_Storage) : nameof(Resource.Inv_Storage), model.FromStorage)
        };

        if (model.IsTransfer) rows.Add((nameof(Resource.Inv_To_Storage), model.ToStorage));

        rows.Add((nameof(Resource.Inv_Responsible), model.Responsible));
        rows.Add((nameof(Resource.Inv_VoucherRecordedBy), model.RecordedBy));

        foreach (var row in rows)
        {
            graphics.DrawString(_localizer[row.Key], label, new XSolidBrush(Gray), Margin, y);
            graphics.DrawString(row.Value ?? string.Empty, text, XBrushes.Black, Margin + 120, y);
            y += 18;
        }

        return y + 8;
    }

    private double DrawProduct(XGraphics graphics, InventoryVoucherPdfDTO model, double y, double width)
    {
        var header = new XFont("Arial", 8.5, XFontStyle.Bold);
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);
        var bold = new XFont("Arial", 9.5, XFontStyle.Bold);
        double category = Margin + (width * 0.52);

        graphics.DrawRectangle(new XSolidBrush(Navy), Margin, y, width, 22);
        graphics.DrawString(_localizer[nameof(Resource.Inv_Product)], header, XBrushes.White, Margin + 8, y + 14);
        graphics.DrawString(_localizer[nameof(Resource.Inv_Category)], header, XBrushes.White, category, y + 14);
        graphics.DrawString(_localizer[nameof(Resource.Inv_Quantity)], header, XBrushes.White, new XRect(Margin, y, width - 8, 22), XStringFormats.CenterRight);
        y += 22;

        graphics.DrawString(model.Product ?? string.Empty, text, XBrushes.Black, new XRect(Margin + 8, y + 6, category - Margin - 16, 14), XStringFormats.TopLeft);
        graphics.DrawString(model.Category ?? string.Empty, text, XBrushes.Black, new XRect(category, y + 6, width * 0.3, 14), XStringFormats.TopLeft);
        graphics.DrawString(model.Quantity.ToString("#,##0.##"), bold, XBrushes.Black, new XRect(Margin, y, width - 8, 26), XStringFormats.CenterRight);
        y += 26;
        graphics.DrawLine(new XPen(Line, 1), Margin, y, Margin + width, y);

        return y + 22;
    }

    private void DrawReason(XGraphics graphics, InventoryVoucherPdfDTO model, double y, double width)
    {
        var label = new XFont("Arial", 9.5, XFontStyle.Bold);
        var text = new XFont("Arial", 9.5, XFontStyle.Regular);

        graphics.DrawRectangle(new XPen(Line, 1), Margin, y, width, 90);
        graphics.DrawString(_localizer[nameof(Resource.Inv_Reason)], label, XBrushes.Black, Margin + 10, y + 18);

        var formatter = new XTextFormatter(graphics);
        formatter.DrawString(model.Reason ?? string.Empty, text, XBrushes.Black, new XRect(Margin + 10, y + 26, width - 20, 58));
    }

    private string Label(string key, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $"{_localizer[key]}: {value}";
    }
}
