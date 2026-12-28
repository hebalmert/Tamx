using Microsoft.Extensions.Localization;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.xLanguage.Resources;

namespace Tamx.xFiles.SignatureHelper;

//Recibo angosto (80 mm) para impresora termica o para enviar al cliente
public class PaymentTicketPdfService : IPaymentTicketPdfService
{
    private const double Width = 226;
    private const double Margin = 14;
    private const double LogoSize = 46;

    private readonly IStringLocalizer _localizer;

    public PaymentTicketPdfService(IStringLocalizer localizer)
    {
        _localizer = localizer;
    }

    public byte[] Create(PaymentTicketDTO model)
    {
        var document = new PdfDocument();
        PdfPage page = document.AddPage();
        page.Width = Width;
        page.Height = 500 + ((model.Rows.Count + model.Payments.Count) * 15);

        using (XGraphics graphics = XGraphics.FromPdfPage(page))
        {
            Draw(graphics, model);
        }

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    private void Draw(XGraphics graphics, PaymentTicketDTO model)
    {
        var name = new XFont("Arial", 11, XFontStyle.Bold);
        var small = new XFont("Arial", 7.5, XFontStyle.Regular);
        var text = new XFont("Arial", 8.5, XFontStyle.Regular);
        var bold = new XFont("Arial", 10.5, XFontStyle.Bold);
        double y = Margin;

        if (DrawLogo(graphics, model.Logo, y)) y += LogoSize + 6;

        y = Center(graphics, model.CorporationName, name, y, 15);
        y = Center(graphics, Label(nameof(Resource.Document), model.CorporationDocument), small, y, 10);
        y = Center(graphics, model.CorporationAddress, small, y, 10);
        y = Center(graphics, Label(nameof(Resource.Phone), model.CorporationPhone), small, y, 10);
        y = Separator(graphics, y);

        y = Center(graphics, model.Title, bold, y, 14);
        y = Center(graphics, $"{model.Number} · {model.Date:g}", small, y, 11);
        y = Separator(graphics, y);

        foreach (PaymentTicketRowDTO row in model.Rows)
        {
            y = Row(graphics, row.Label, row.Value, text, y);
        }

        y = Separator(graphics, y);

        if (!model.HideBalances)
        {
            y = Row(graphics, _localizer[nameof(Resource.Ticket_PreviousBalance)], model.PreviousBalance.ToString("N2"), text, y);
        }

        foreach (PaymentTicketLineDTO payment in model.Payments)
        {
            y = Row(graphics, payment.Label, payment.Amount.ToString("N2"), bold, y);
        }

        if (model.Discount > 0)
        {
            y = Row(graphics, _localizer[nameof(Resource.Ticket_Discount)], model.Discount.ToString("N2"), text, y);
        }

        if (!model.HideBalances)
        {
            y = Row(graphics, _localizer[nameof(Resource.Invoice_Balance)], model.Balance.ToString("N2"), bold, y);
        }

        if (model.PaidInFull)
        {
            y += 8;
            graphics.DrawRectangle(new XPen(XColors.Black, 1.5), Margin, y, Width - (Margin * 2), 22);
            Center(graphics, _localizer[nameof(Resource.Ticket_PaidInFull)], bold, y + 5, 14);
            y += 30;
        }

        if (model.SignatureLabel != null)
        {
            y += 34;
            graphics.DrawLine(new XPen(XColors.Black, 0.8), Margin + 20, y, Width - Margin - 20, y);
            y = Center(graphics, model.SignatureLabel, small, y + 3, 11);
        }

        y += 8;
        y = Center(graphics, model.Footer, small, y, 10);
        Center(graphics, model.Thanks, small, y, 10);
    }

    //Sin logo (o con un formato no soportado) el recibo sale igual
    private static bool DrawLogo(XGraphics graphics, byte[]? logo, double y)
    {
        if (logo == null || logo.Length == 0) return false;

        try
        {
            using XImage image = XImage.FromStream(() => new MemoryStream(logo));
            double scale = Math.Min(LogoSize / image.PixelWidth, LogoSize / image.PixelHeight);
            double width = image.PixelWidth * scale;
            graphics.DrawImage(image, (Width - width) / 2, y, width, image.PixelHeight * scale);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static double Center(XGraphics graphics, string? value, XFont font, double y, double height)
    {
        if (string.IsNullOrWhiteSpace(value)) return y;

        graphics.DrawString(value, font, XBrushes.Black, new XRect(Margin, y, Width - (Margin * 2), height), XStringFormats.TopCenter);
        return y + height;
    }

    private static double Row(XGraphics graphics, string label, string? value, XFont font, double y)
    {
        var area = new XRect(Margin, y, Width - (Margin * 2), 13);
        graphics.DrawString(label, font, XBrushes.Black, area, XStringFormats.TopLeft);
        graphics.DrawString(value ?? string.Empty, font, XBrushes.Black, area, XStringFormats.TopRight);
        return y + 15;
    }

    private static double Separator(XGraphics graphics, double y)
    {
        var pen = new XPen(XColors.Gray, 0.8) { DashStyle = XDashStyle.Dash };
        graphics.DrawLine(pen, Margin, y + 4, Width - Margin, y + 4);
        return y + 11;
    }

    private string Label(string key, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $"{_localizer[key]}: {value}";
    }
}
