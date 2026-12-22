using System.Globalization;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The shop at a glance: the money in four figures and two charts, all from the saved work orders.
public class DashboardView : XtraUserControl
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    private readonly IWorkOrderRepository _orders;

    private readonly Figure _count = new Figure("İş emri sayısı");
    private readonly Figure _completed = new Figure("Tamamlanan ciro");
    private readonly Figure _approved = new Figure("Onaylı, atölyede");
    private readonly Figure _quoted = new Figure("Cevap bekleyen teklif");
    private readonly ChartControl _statusChart = new ChartControl();
    private readonly ChartControl _partChart = new ChartControl();

    public DashboardView() : this(new WorkOrderRepository())
    {
    }

    public DashboardView(IWorkOrderRepository orders)
    {
        _orders = orders;
        BuildCharts();
        BuildFigures();

        // The screen is kept after the first visit, so count again each time it is shown.
        VisibleChanged += (_, _) =>
        {
            if (Visible)
                Reload();
        };
        Load += (_, _) => Reload();
    }

    private void BuildFigures()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = 120, ColumnCount = 4, RowCount = 1, Padding = new Padding(8, 8, 8, 0) };
        foreach (Figure figure in new[] { _count, _completed, _approved, _quoted })
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            row.Controls.Add(figure.Panel);
        }
        Controls.Add(row);
    }

    private void BuildCharts()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        foreach ((ChartControl chart, string title) in new[] { (_statusChart, "İş emirlerinin durumu"), (_partChart, "En çok istenen parçalar") })
        {
            chart.Dock = DockStyle.Fill;
            chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
            chart.Titles.Add(new ChartTitle { Text = title, Font = new Font("Segoe UI Semibold", 12F) });
            row.Controls.Add(chart);
        }
        _partChart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        Controls.Add(row);
    }

    private void Reload()
    {
        Ui.Run(() =>
        {
            ShopSummary summary = ShopSummary.From(_orders.GetAll());

            _count.Set(summary.OrderCount.ToString(Turkish));
            _completed.Set(summary.CompletedTotal.ToString("C0", Turkish));
            _approved.Set(summary.ApprovedTotal.ToString("C0", Turkish));
            _quoted.Set(summary.QuoteTotal.ToString("C0", Turkish));

            DrawStatus(summary);
            DrawParts(summary);
        });
    }

    private void DrawStatus(ShopSummary summary)
    {
        var series = new Series("Durum", ViewType.Doughnut);
        foreach (StatusCount status in summary.ByStatus)
            series.Points.Add(new SeriesPoint(Names.Of(status.Status), status.Count));

        series.Label.TextPattern = "{V}";
        series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
        series.LegendTextPattern = "{A}";

        _statusChart.Series.Clear();
        _statusChart.Series.Add(series);
        _statusChart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
    }

    private void DrawParts(ShopSummary summary)
    {
        var series = new Series("Parça", ViewType.Bar);
        // A rotated chart draws from the bottom up, so the busiest part is added last to sit on top.
        foreach (PartCount part in summary.TopParts.Reverse())
            series.Points.Add(new SeriesPoint(part.Name, part.Count));

        series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
        ((BarSeriesView)series.View).Color = Theme.Accent;

        _partChart.Series.Clear();
        _partChart.Series.Add(series);
        if (_partChart.Diagram is XYDiagram diagram)
        {
            diagram.Rotated = true;
            diagram.AxisY.WholeRange.AlwaysShowZeroLevel = true;
            diagram.AxisY.NumericScaleOptions.AutoGrid = false;
            diagram.AxisY.NumericScaleOptions.GridSpacing = 1;
        }
    }

    // One big number with its name under it.
    private sealed class Figure
    {
        private readonly LabelControl _value = new LabelControl();

        public PanelControl Panel { get; } = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(8) };

        public Figure(string caption)
        {
            var name = new LabelControl { Text = caption, Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 30 };
            name.Appearance.Font = new Font("Segoe UI", 10F);
            name.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

            _value.Dock = DockStyle.Fill;
            _value.AutoSizeMode = LabelAutoSizeMode.None;
            _value.Appearance.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold);
            _value.Appearance.ForeColor = Theme.Accent;
            _value.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            _value.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            Panel.Controls.Add(_value);
            Panel.Controls.Add(name);
        }

        public void Set(string value) => _value.Text = value;
    }
}
