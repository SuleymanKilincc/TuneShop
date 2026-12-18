using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The car models the shop knows: factory figures, how they perform as they left the factory,
// and the parts each one came with.
public class VehiclesView : XtraUserControl
{
    private readonly IVehicleRepository _vehicles;

    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly GridControl _factoryGrid;
    private readonly GridView _factoryView;
    private readonly LabelControl _count = new LabelControl();

    public VehiclesView() : this(new VehicleRepository())
    {
    }

    public VehiclesView(IVehicleRepository vehicles)
    {
        _vehicles = vehicles;
        (_grid, _view) = Ui.CreateGrid();
        (_factoryGrid, _factoryView) = Ui.CreateGrid();

        BuildToolbar();
        BuildBody();

        _view.FocusedRowChanged += (_, _) => ShowFactoryParts();
        _view.RowCellStyle += (_, e) =>
        {
            // The class is the one cell people look for first, so it gets its class colour.
            if (e.Column.FieldName == nameof(VehicleRow.Rating) && _view.GetRow(e.RowHandle) is VehicleRow row)
            {
                e.Appearance.ForeColor = Theme.ClassColor(row.Class);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        };
        _view.DoubleClick += (_, _) => EditSelected();
        Load += (_, _) => Reload();
    }

    private void BuildToolbar()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        SimpleButton add = Ui.Button("Yeni araç", 16, 120);
        SimpleButton edit = Ui.Button("Düzenle", 146, 110);
        SimpleButton delete = Ui.Button("Sil", 266, 90);
        add.Click += (_, _) => AddVehicle();
        edit.Click += (_, _) => EditSelected();
        delete.Click += (_, _) => DeleteSelected();

        _count.Location = new Point(380, 19);
        _count.AutoSizeMode = LabelAutoSizeMode.None;
        _count.Size = new Size(300, 22);

        bar.Controls.AddRange(new Control[] { add, edit, delete, _count });
        Controls.Add(bar);
    }

    private void BuildBody()
    {
        _factoryView.OptionsView.ColumnAutoWidth = true;

        var title = new LabelControl { Dock = DockStyle.Top, Text = "Fabrika parçaları", Height = 30, Padding = new Padding(8, 6, 0, 0) };
        title.Appearance.Font = new Font("Segoe UI Semibold", 10F);
        title.Appearance.ForeColor = Theme.Accent;

        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 300,
            // The model list keeps its height; the factory parts below take what is left.
            FixedPanel = SplitFixedPanel.Panel1
        };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_factoryGrid);
        split.Panel2.Controls.Add(title);
        // The title was added last, so it is laid out first and sits above the grid.

        Controls.Add(split);
        Controls.SetChildIndex(split, 0);
    }

    private void Reload(int? selectId = null)
    {
        int? keep = selectId ?? Selected()?.Id;

        Ui.Run(() =>
        {
            var rows = _vehicles.GetAll().Select(v => new VehicleRow(v)).ToList();
            _grid.DataSource = rows;
            _count.Text = $"{rows.Count} araç modeli";

            _view.PopulateColumns();
            Column(nameof(VehicleRow.Model), "Model", 200);
            Column(nameof(VehicleRow.Year), "Yıl", 70);
            Column(nameof(VehicleRow.Type), "Tür", 90);
            Column(nameof(VehicleRow.Drivetrain), "Çekiş", 120);
            Column(nameof(VehicleRow.Horsepower), "Güç (hp)", 90);
            Column(nameof(VehicleRow.Torque), "Tork (Nm)", 100);
            Column(nameof(VehicleRow.Weight), "Ağırlık (kg)", 110);
            Column(nameof(VehicleRow.ZeroToHundred), "0-100 km/s (sn)", 130);
            Column(nameof(VehicleRow.TopSpeed), "Maks. hız (km/s)", 130);
            Column(nameof(VehicleRow.Rating), "Sınıf", 110);

            if (keep != null)
            {
                int row = rows.FindIndex(r => r.Id == keep);
                if (row >= 0)
                    _view.FocusedRowHandle = _view.GetRowHandle(row);
            }
            ShowFactoryParts();
        });
    }

    private void Column(string field, string caption, int width)
    {
        _view.Columns[field].Caption = caption;
        _view.Columns[field].Width = width;
    }

    private void ShowFactoryParts()
    {
        Vehicle? vehicle = Selected();
        var parts = vehicle == null
            ? new List<FactoryPartRow>()
            : vehicle.StockParts.OrderBy(p => p.Category).Select(p => new FactoryPartRow(p)).ToList();

        _factoryGrid.DataSource = parts;
        _factoryView.PopulateColumns();
        if (_factoryView.Columns.Count == 0)
            return;
        _factoryView.Columns[nameof(FactoryPartRow.Category)].Caption = "Parça";
        _factoryView.Columns[nameof(FactoryPartRow.Name)].Caption = "Ad";
        _factoryView.Columns[nameof(FactoryPartRow.Weight)].Caption = "Ağırlık (kg)";
    }

    private Vehicle? Selected() => (_view.GetFocusedRow() as VehicleRow)?.Vehicle;

    private void AddVehicle()
    {
        using var dialog = new VehicleEditForm(null);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Vehicle saved = dialog.Saved;
        if (Ui.Run(() => _vehicles.Add(saved)))
            Reload(saved.Id);
    }

    private void EditSelected()
    {
        Vehicle? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir araç seçin.");
            return;
        }

        // A fresh copy, so pressing Cancel changes nothing in the list.
        Vehicle? copy = null;
        if (!Ui.Run(() => copy = _vehicles.GetById(current.Id)) || copy == null)
            return;

        using var dialog = new VehicleEditForm(copy);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Vehicle saved = dialog.Saved;
        if (Ui.Run(() => _vehicles.Update(saved)))
            Reload(saved.Id);
    }

    private void DeleteSelected()
    {
        Vehicle? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir araç seçin.");
            return;
        }

        if (!Ui.Confirm($"{current.Model} ({current.Year}) silinsin mi?\nFabrika parçaları da silinir."))
            return;

        if (Ui.Run(() => _vehicles.Delete(current.Id)))
            Reload();
    }

    // One line of the list: the car plus what the calculation engine says about it.
    private sealed class VehicleRow
    {
        [Browsable(false)]
        public Vehicle Vehicle { get; }
        [Browsable(false)]
        public int Id => Vehicle.Id;
        public string Model => Vehicle.Model;
        public int Year => Vehicle.Year;
        public string Type => Names.Of(Vehicle.Type);
        public string Drivetrain => Names.Of(Vehicle.Drivetrain);
        public int Horsepower => Vehicle.Horsepower;
        public int Torque => Vehicle.Torque;
        public double Weight => Vehicle.Weight;
        public double? ZeroToHundred { get; }
        public double TopSpeed { get; }
        public string Rating { get; }
        [Browsable(false)]
        public PerformanceClass Class { get; }

        public VehicleRow(Vehicle vehicle)
        {
            Vehicle = vehicle;
            var build = new Build(vehicle);
            ZeroToHundred = PerformanceCalculator.CalculateZeroToHundredSeconds(build) is double s ? Math.Round(s, 1) : null;
            TopSpeed = Math.Round(PerformanceCalculator.CalculateTopSpeedKmh(build));
            PerformanceRating rating = PerformanceCalculator.CalculateRating(build);
            Class = rating.Class;
            Rating = $"{rating.Class}  {rating.Index}";
        }
    }

    private sealed class FactoryPartRow
    {
        public string Category { get; }
        public string Name { get; }
        public double Weight { get; }

        public FactoryPartRow(Part part)
        {
            Category = Names.Of(part.Category);
            Name = part.Name;
            Weight = part.Weight;
        }
    }
}
