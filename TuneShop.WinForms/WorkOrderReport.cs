using System.Drawing.Printing;
using System.Globalization;
using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using TuneShop.Core.Models;

namespace TuneShop.WinForms;

// The printed quote / work order. It is drawn in code, so the layout lives in the repository
// and needs no designer file.
public static class WorkOrderReport
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
    private static readonly Color Ink = Color.FromArgb(40, 40, 40);
    private static readonly Color Muted = Color.FromArgb(110, 110, 110);

    // Content width: A4 is 827 wide in hundredths of an inch, minus the two margins of 50.
    private const float Width = 727;

    private sealed record LineRow(string Category, string Name, string Price, string Hours, string Labor);

    public static void ExportPdf(WorkOrder order, string path)
    {
        using XtraReport report = Create(order);
        report.ExportToPdf(path);
    }

    // Asks where to put the PDF, writes it and opens it.
    public static void SaveWithDialog(IWin32Window owner, WorkOrder order)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = $"Teklif_{order.Id:0000}_{order.CustomerVehicle?.Plate}.pdf",
            Title = "Teklifi PDF olarak kaydet"
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return;

        if (Ui.Run(() => ExportPdf(order, dialog.FileName)))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
    }

    public static XtraReport Create(WorkOrder order)
    {
        var rows = order.Lines
            .Select(l => new LineRow(
                Names.Of(l.Category),
                l.PartName,
                Money(l.Price),
                l.LaborHours.ToString("0.##", Turkish),
                Money(l.LaborHours * order.HourlyRate)))
            .ToList();

        var report = new XtraReport
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4,
            Margins = new DXMargins(50, 50, 50, 60),
            ReportUnit = ReportUnit.HundredthsOfAnInch,
            DataSource = rows,
            DisplayName = $"Teklif {order.Id:0000}"
        };

        report.Bands.Add(new TopMarginBand { HeightF = 50 });
        report.Bands.Add(BuildHeader(order));
        report.Bands.Add(BuildDetail());
        report.Bands.Add(BuildTotals(order));
        report.Bands.Add(new BottomMarginBand { HeightF = 60, Controls = { Note(), PageNumber() } });
        return report;
    }

    // ---------------------------------------------------------------- bands

    private static ReportHeaderBand BuildHeader(WorkOrder order)
    {
        CustomerVehicle? car = order.CustomerVehicle;
        Customer? customer = car?.Customer;

        var band = new ReportHeaderBand { HeightF = 232 };
        band.Controls.Add(Text("TUNESHOP", 0, 0, 360, 40, 24, bold: true, color: Color.FromArgb(235, 130, 40)));
        band.Controls.Add(Text($"TEKLİF / İŞ EMRİ  {order.Id:0000}", 330, 4, Width - 330, 34, 14, bold: true, align: TextAlignment.TopRight));

        band.Controls.Add(Text(
            $"Tarih: {order.CreatedAt.ToLocalTime():dd.MM.yyyy}      Durum: {Names.Of(order.Status)}",
            0, 46, Width, 22, 10, color: Muted));

        band.Controls.Add(Text("MÜŞTERİ", 0, 84, 340, 20, 9, bold: true, color: Muted));
        band.Controls.Add(Text(customer?.FullName ?? "-", 0, 104, 340, 24, 12, bold: true));
        band.Controls.Add(Text(Phone(customer?.Phone), 0, 128, 340, 22, 10));

        band.Controls.Add(Text("ARAÇ", 380, 84, 347, 20, 9, bold: true, color: Muted));
        band.Controls.Add(Text(car?.Vehicle == null ? "-" : $"{car.Vehicle.Model} ({car.Vehicle.Year})", 380, 104, 347, 24, 12, bold: true));
        band.Controls.Add(Text(car?.Plate ?? "", 380, 128, 347, 22, 10));

        band.Controls.Add(new XRLine { LocationF = new PointF(0, 166), SizeF = new SizeF(Width, 4), ForeColor = Color.FromArgb(235, 130, 40) });

        band.Controls.Add(Row(190, header: true, "Parça türü", "Parça", "Fiyat", "İşçilik (saat)", "İşçilik tutarı"));
        return band;
    }

    private static DetailBand BuildDetail()
    {
        var band = new DetailBand { HeightF = 28 };
        band.Controls.Add(Row(0, header: false, "[Category]", "[Name]", "[Price]", "[Hours]", "[Labor]"));
        return band;
    }

    private static ReportFooterBand BuildTotals(WorkOrder order)
    {
        var band = new ReportFooterBand { HeightF = 130 };
        band.Controls.Add(Text($"Parça toplamı", 400, 16, 170, 24, 11, align: TextAlignment.TopRight));
        band.Controls.Add(Text(Money(order.PartsTotal), 580, 16, 147, 24, 11, align: TextAlignment.TopRight));
        band.Controls.Add(Text($"İşçilik ({order.LaborHours.ToString("0.##", Turkish)} saat × {Money(order.HourlyRate)})", 300, 42, 270, 24, 11, align: TextAlignment.TopRight));
        band.Controls.Add(Text(Money(order.LaborTotal), 580, 42, 147, 24, 11, align: TextAlignment.TopRight));
        band.Controls.Add(new XRLine { LocationF = new PointF(400, 76), SizeF = new SizeF(327, 4) });
        band.Controls.Add(Text("GENEL TOPLAM", 380, 86, 190, 30, 13, bold: true, align: TextAlignment.TopRight));
        band.Controls.Add(Text(Money(order.GrandTotal), 570, 86, 157, 30, 13, bold: true, color: Color.FromArgb(235, 130, 40), align: TextAlignment.TopRight));
        return band;
    }

    private static XRLabel Note() =>
        Text("Fiyatlar teklif tarihindeki katalog fiyatlarıdır; sonradan değişen fiyatlar bu belgeyi etkilemez.", 0, 10, 560, 20, 8, color: Muted);

    private static XRPageInfo PageNumber() => new XRPageInfo
    {
        LocationF = new PointF(Width - 120, 10),
        SizeF = new SizeF(120, 20),
        Format = "Sayfa {0} / {1}",
        Font = new DXFont("Segoe UI", 8),
        ForeColor = Muted,
        TextAlignment = TextAlignment.TopRight
    };

    // ---------------------------------------------------------------- pieces

    // One table row of five columns. The header row has plain words; the detail row has [field] expressions.
    private static XRTable Row(float y, bool header, params string[] cells)
    {
        float[] widths = { 110, 257, 110, 110, 140 };

        var table = new XRTable
        {
            LocationF = new PointF(0, y),
            SizeF = new SizeF(Width, 28),
            Borders = BorderSide.Bottom,
            BorderColor = Color.FromArgb(200, 200, 200)
        };
        table.BeginInit();

        var row = new XRTableRow { HeightF = 28 };
        for (int i = 0; i < cells.Length; i++)
        {
            var cell = new XRTableCell
            {
                WidthF = widths[i],
                Padding = new PaddingInfo(6, 6, 0, 0),
                Font = new DXFont("Segoe UI", header ? 9 : 10, header ? DXFontStyle.Bold : DXFontStyle.Regular),
                ForeColor = header ? Color.White : Ink,
                BackColor = header ? Color.FromArgb(60, 60, 60) : Color.White,
                TextAlignment = i >= 2 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft
            };

            if (header)
                cell.Text = cells[i];
            else
                cell.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", cells[i]));
            row.Cells.Add(cell);
        }

        table.Rows.Add(row);
        table.EndInit();
        return table;
    }

    private static XRLabel Text(string text, float x, float y, float width, float height, float size,
        bool bold = false, Color? color = null, TextAlignment align = TextAlignment.TopLeft) => new XRLabel
    {
        Text = text,
        LocationF = new PointF(x, y),
        SizeF = new SizeF(width, height),
        Font = new DXFont("Segoe UI", size, bold ? DXFontStyle.Bold : DXFontStyle.Regular),
        ForeColor = color ?? Ink,
        TextAlignment = align,
        Borders = BorderSide.None
    };

    private static string Money(decimal amount) => amount.ToString("C2", Turkish);

    // 05551234567 -> 0555 123 45 67, the way the customer screen shows it.
    private static string Phone(string? digits) =>
        digits is { Length: 11 } ? $"{digits[..4]} {digits[4..7]} {digits[7..9]} {digits[9..]}" : digits ?? "";
}
