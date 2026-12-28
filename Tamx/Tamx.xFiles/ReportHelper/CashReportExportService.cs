using ClosedXML.Excel;
using Microsoft.Extensions.Localization;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Tamx.DomainLogic.EntitiesSoftDTO;
using Tamx.xLanguage.Resources;

namespace Tamx.xFiles.ReportHelper;

public class CashReportExportService : ICashReportExportService
{
    private const double Margin = 18;
    private const double RowHeight = 16;

    //Fecha, tipo, detalle, forma de pago, monto
    private static readonly double[] Columns = [90, 70, 250, 80, 90];

    private readonly IStringLocalizer _localizer;

    public CashReportExportService(IStringLocalizer localizer)
    {
        _localizer = localizer;
    }

    public byte[] Excel(CashReportDTO model)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Data");

        sheet.Cell(1, 1).Value = $"{model.CorporationName} - {_localizer[nameof(Resource.CashReport_Title)]}";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(2, 1).Value = $"{model.From:d} - {model.To:d}";

        int row = 4;
        foreach (var total in Totals(model))
        {
            sheet.Cell(row, 1).Value = total.Name;
            sheet.Cell(row, 2).Value = total.Balance;
            sheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        row++;
        string[] headers = Headers();
        for (int column = 0; column < headers.Length; column++)
        {
            sheet.Cell(row, column + 1).Value = headers[column];
            sheet.Cell(row, column + 1).Style.Font.Bold = true;
        }

        foreach (var line in model.Lines)
        {
            row++;
            sheet.Cell(row, 1).Value = line.Date;
            sheet.Cell(row, 1).Style.DateFormat.Format = "mm/dd/yyyy hh:mm";
            sheet.Cell(row, 2).Value = line.KindName;
            sheet.Cell(row, 3).Value = $"{line.Who} - {line.Detail}";
            sheet.Cell(row, 4).Value = line.MethodName;
            sheet.Cell(row, 5).Value = line.Amount;
            sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] Pdf(CashReportDTO model)
    {
        var title = new XFont("Arial", 14, XFontStyle.Bold);
        var bold = new XFont("Arial", 8.5, XFontStyle.Bold);
        var text = new XFont("Arial", 8.5, XFontStyle.Regular);

        var document = new PdfDocument();
        PdfPage page = NewPage(document);
        XGraphics graphics = XGraphics.FromPdfPage(page);
        double y = Margin + 14;

        graphics.DrawString(model.CorporationName, title, XBrushes.Black, Margin, y);
        y += 18;
        graphics.DrawString($"{_localizer[nameof(Resource.CashReport_Title)]}  {model.From:d} - {model.To:d}", bold, XBrushes.Black, Margin, y);
        y += 20;

        foreach (var total in Totals(model))
        {
            graphics.DrawString(total.Name, text, XBrushes.Black, Margin, y);
            graphics.DrawString(total.Balance.ToString("N2"), text, XBrushes.Black, new XRect(Margin + 150, y - 8, 90, 10), XStringFormats.TopRight);
            y += 12;
        }

        y += 12;
        DrawRow(graphics, bold, Headers(), y);
        y += RowHeight;

        foreach (var line in model.Lines)
        {
            if (y > page.Height - Margin)
            {
                graphics.Dispose();
                page = NewPage(document);
                graphics = XGraphics.FromPdfPage(page);
                y = Margin + 10;
                DrawRow(graphics, bold, Headers(), y);
                y += RowHeight;
            }

            DrawRow(graphics, text,
                [line.Date.ToString("g"), line.KindName, Fit($"{line.Who} - {line.Detail}", 58), line.MethodName, line.Amount.ToString("N2")], y);
            y += RowHeight;
        }

        graphics.Dispose();

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    private static PdfPage NewPage(PdfDocument document)
    {
        PdfPage page = document.AddPage();
        page.Size = PageSize.Letter;
        return page;
    }

    private string[] Headers()
    {
        return
        [
            _localizer[nameof(Resource.CashReport_Date)],
            _localizer[nameof(Resource.CashReport_Type)],
            _localizer[nameof(Resource.CashReport_Detail)],
            _localizer[nameof(Resource.PaymentMethod)],
            _localizer[nameof(Resource.Payroll_Amount)]
        ];
    }

    private List<CashMethodDTO> Totals(CashReportDTO model)
    {
        List<CashMethodDTO> totals =
        [
            new() { Name = _localizer[nameof(Resource.CashReport_MoneyIn)], Balance = model.MoneyIn },
            new() { Name = _localizer[nameof(Resource.CashReport_MoneyOut)], Balance = model.MoneyOut },
            new() { Name = _localizer[nameof(Resource.CashReport_Balance)], Balance = model.Balance }
        ];
        totals.AddRange(model.Methods);
        return totals;
    }

    private static string Fit(string value, int length) => value.Length <= length ? value : value[..length] + "...";

    private static void DrawRow(XGraphics graphics, XFont font, string[] values, double y)
    {
        double x = Margin;
        for (int column = 0; column < values.Length; column++)
        {
            //El monto va alineado a la derecha
            XStringFormat format = column == values.Length - 1 ? XStringFormats.TopRight : XStringFormats.TopLeft;
            graphics.DrawString(values[column], font, XBrushes.Black, new XRect(x, y - 8, Columns[column] - 4, 12), format);
            x += Columns[column];
        }
    }
}
