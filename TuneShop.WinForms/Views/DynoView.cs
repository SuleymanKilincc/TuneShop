using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGauges.Win;
using DevExpress.XtraGauges.Win.Gauges.Circular;
using TuneShop.Core.Dyno;

namespace TuneShop.WinForms.Views;

// The dyno panel: three dials with the peak figures and the power and torque curves,
// the factory car dashed and the tuned car solid. It only draws the curves it is given.
public class DynoView : XtraUserControl
{
    private static readonly Color PowerColor = Theme.Accent;
    private static readonly Color TorqueColor = Color.FromArgb(64, 160, 255);

    private readonly Dial _power = new Dial("Tepe güç", "hp");
    private readonly Dial _torque = new Dial("Tepe tork", "Nm");
    private readonly Dial _rpm = new Dial("Devir sınırı", "rpm");
    private readonly ChartControl _chart = new ChartControl();

    public DynoView()
    {
        BuildDials();
        BuildChart();
    }

    private void BuildDials()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = 190, ColumnCount = 3, RowCount = 1 };
        for (int i = 0; i < 3; i++)
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        row.Controls.Add(_power.Panel, 0, 0);
        row.Controls.Add(_torque.Panel, 1, 0);
        row.Controls.Add(_rpm.Panel, 2, 0);

        // On a short window the dials give some height back to the chart.
        Resize += (_, _) => row.Height = Math.Clamp((int)(Height * 0.42), 150, 210);

        Controls.Add(row);
    }

    private void BuildChart()
    {
        _chart.Dock = DockStyle.Fill;
        _chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
        _chart.Legend.Direction = LegendDirection.LeftToRight;
        _chart.Legend.Font = new Font("Segoe UI", 8F);
        _chart.Legend.Margins.All = 2;
        _chart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
        _chart.Legend.AlignmentVertical = LegendAlignmentVertical.TopOutside;
        _chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        Controls.Add(_chart);
        Controls.SetChildIndex(_chart, 0);
    }

    // stock is the factory car, now the car as it is tuned. Either can be missing: a build
    // that makes no power cannot be put on the dyno.
    public void Show(DynoCurve? stock, DynoCurve? now)
    {
        if (now == null)
        {
            _power.Clear();
            _torque.Clear();
            _rpm.Clear();
            _chart.Series.Clear();
            return;
        }

        DynoCurve factory = stock ?? now;
        _power.Set(now.PeakPower.Horsepower, Math.Max(factory.PeakPower.Horsepower * 2.5, now.PeakPower.Horsepower * 1.15), 100,
            $"@ {now.PeakPower.Rpm} rpm");
        _torque.Set(now.PeakTorque.Torque, Math.Max(factory.PeakTorque.Torque * 2.5, now.PeakTorque.Torque * 1.15), 100,
            $"@ {now.PeakTorque.Rpm} rpm");
        _rpm.Set(now.RedlineRpm, Math.Max(10000, now.RedlineRpm * 1.15), 1000, "");

        DrawChart(stock, now);
    }

    private void DrawChart(DynoCurve? stock, DynoCurve now)
    {
        _chart.Series.Clear();

        if (stock != null)
        {
            AddSeries("Güç - fabrika", stock, p => p.Horsepower, PowerColor, dashed: true, secondary: false);
            AddSeries("Tork - fabrika", stock, p => p.Torque, TorqueColor, dashed: true, secondary: true);
        }
        AddSeries("Güç (hp)", now, p => p.Horsepower, PowerColor, dashed: false, secondary: false);
        AddSeries("Tork (Nm)", now, p => p.Torque, TorqueColor, dashed: false, secondary: true);

        if (_chart.Diagram is XYDiagram diagram)
        {
            diagram.AxisX.Title.Text = "Motor devri (rpm)";
            diagram.AxisX.Title.Visibility = DevExpress.Utils.DefaultBoolean.True;
            diagram.AxisX.WholeRange.AlwaysShowZeroLevel = false;
            diagram.AxisY.Title.Text = "Güç (hp)";
            diagram.AxisY.Title.Visibility = DevExpress.Utils.DefaultBoolean.True;
            diagram.AxisY.WholeRange.AlwaysShowZeroLevel = true;
            diagram.AxisY.Title.TextColor = PowerColor;
            diagram.AxisY.Title.Font = diagram.AxisX.Title.Font = new Font("Segoe UI", 9F);

            if (diagram.SecondaryAxesY.Count > 0)
            {
                SecondaryAxisY axis = diagram.SecondaryAxesY[0];
                axis.Title.Text = "Tork (Nm)";
                axis.Title.Visibility = DevExpress.Utils.DefaultBoolean.True;
                axis.Title.TextColor = TorqueColor;
                axis.Title.Font = new Font("Segoe UI", 9F);
                axis.WholeRange.AlwaysShowZeroLevel = true;
            }
        }
    }

    private void AddSeries(string name, DynoCurve curve, Func<DynoPoint, double> value, Color color, bool dashed, bool secondary)
    {
        var series = new Series(name, ViewType.Spline);
        foreach (DynoPoint point in curve.Points)
            series.Points.Add(new SeriesPoint(point.Rpm, value(point)));

        var view = (SplineSeriesView)series.View;
        view.Color = dashed ? Color.FromArgb(150, color) : color;
        view.LineStyle.Thickness = dashed ? 2 : 3;
        view.LineStyle.DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid;
        view.MarkerVisibility = DevExpress.Utils.DefaultBoolean.False;

        _chart.Series.Add(series);

        if (secondary)
        {
            var diagram = (XYDiagram)_chart.Diagram;
            if (diagram.SecondaryAxesY.Count == 0)
                diagram.SecondaryAxesY.Add(new SecondaryAxisY("Tork"));
            view.AxisY = diagram.SecondaryAxesY[0];
        }
    }

    // One round dial with its caption and the number under it.
    private sealed class Dial
    {
        private readonly GaugeControl _gauge = new GaugeControl();
        private readonly ArcScaleComponent _scale;
        private readonly LabelControl _value = new LabelControl();
        private readonly LabelControl _note = new LabelControl();
        private readonly string _unit;
        private readonly string _caption;

        public Control Panel { get; }

        public Dial(string caption, string unit)
        {
            _unit = unit;
            _caption = caption;

            var circular = new CircularGauge();
            circular.AddDefaultElements();
            circular.BackgroundLayers[0].ShapeType = DevExpress.XtraGauges.Core.Model.BackgroundLayerShapeType.CircularFull_Style6;
            _scale = circular.Scales[0];
            _scale.MinValue = 0;
            _scale.MaxValue = 100;
            _scale.MajorTickCount = 6;
            _scale.MinorTickCount = 4;
            // The needle glides to its new value with a little overshoot, like a real gauge.
            _scale.EasingMode = DevExpress.XtraGauges.Core.Model.EasingMode.EaseOut;
            _scale.EasingFunction = new DevExpress.XtraGauges.Core.Model.BackEase();
            // A black dial with light numbers and ticks and an orange needle, to match the dark skin.
            var light = new DevExpress.XtraGauges.Core.Drawing.SolidBrushObject(Color.FromArgb(235, 235, 235));
            circular.Needles[0].ShapeType = DevExpress.XtraGauges.Core.Model.NeedleShapeType.CircularFull_Style3;
            _scale.AppearanceTickmarkText.TextBrush = light;
            _scale.AppearanceMajorTickmark.BorderBrush = light;
            _scale.AppearanceMajorTickmark.ContentBrush = light;
            _scale.AppearanceMinorTickmark.BorderBrush = light;
            _scale.AppearanceMinorTickmark.ContentBrush = light;
            _gauge.Gauges.Add(circular);
            _gauge.Dock = DockStyle.Fill;

            _note.Dock = DockStyle.Bottom;
            _note.AutoSizeMode = LabelAutoSizeMode.None;
            _note.Height = 20;
            _note.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            _note.Appearance.ForeColor = Color.Gray;

            _value.Dock = DockStyle.Bottom;
            _value.AutoSizeMode = LabelAutoSizeMode.None;
            _value.Height = 30;
            _value.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            _value.Appearance.ForeColor = Theme.Accent;
            _value.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

            var panel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            panel.Controls.Add(_gauge);
            panel.Controls.Add(_note);
            panel.Controls.Add(_value);
            Panel = panel;
        }

        // The scale ends at a round number at or above max, so the dial shows how far the car has come.
        public void Set(double value, double max, double round, string note)
        {
            _scale.MaxValue = (float)(Math.Ceiling(max / round) * round);
            _scale.MajorTickCount = (int)Math.Min(11, _scale.MaxValue / round + 1);
            _scale.Value = (float)value;
            _value.Text = $"{value:0} {_unit}";
            _note.Text = note.Length == 0 ? _caption : $"{_caption} {note}";
        }

        public void Clear()
        {
            _scale.Value = 0;
            _value.Text = "-";
            _note.Text = _caption;
        }
    }
}
