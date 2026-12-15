using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The saved quotes and work orders: follow each one from offer to finished job and print it.
public class WorkOrdersView : XtraUserControl
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    private readonly IWorkOrderRepository _orders;

    private readonly GridControl _grid = new GridControl();
    private readonly GridView _view = new GridView();
    private readonly GridControl _lineGrid;
    private readonly GridView _lineView;
    private readonly LabelControl _count = new LabelControl();
    private readonly LabelControl _lineTitle = new LabelControl();

    private List<WorkOrder> _list = new List<WorkOrder>();

    public WorkOrdersView() : this(new WorkOrderRepository())
    {
    }

    public WorkOrdersView(IWorkOrderRepository orders)
    {
        _orders = orders;
        (_lineGrid, _lineView) = Ui.CreateGrid();

        BuildToolbar();
        BuildGrids();

        VisibleChanged += (_, _) =>
        {
            // The screen is kept after the first visit, so show what was saved meanwhile.
            if (Visible)
                Reload();
        };
        Load += (_, _) => Reload();
    }

    private void BuildToolbar()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        SimpleButton approve = Ui.Button("Onayla", 16, 110);
        SimpleButton complete = Ui.Button("Tamamla", 136, 110);
        SimpleButton cancel = Ui.Button("İptal et", 256, 110);
        SimpleButton pdf = Ui.Button("PDF", 396, 90);
        SimpleButton delete = Ui.Button("Sil", 496, 90);
        approve.Click += (_, _) => Change(o => o.Approve());
        complete.Click += (_, _) => Change(o => o.Complete());
        cancel.Click += (_, _) => Change(o => o.Cancel());
        pdf.Click += (_, _) => MakePdf();
        delete.Click += (_, _) => DeleteSelected();

        _count.Location = new Point(610, 19);
        _count.AutoSizeMode = LabelAutoSizeMode.None;
        _count.Size = new Size(240, 22);

        bar.Controls.AddRange(new Control[] { approve, complete, cancel, pdf, delete, _count });
        Controls.Add(bar);
    }

    private void BuildGrids()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);

        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ColumnAutoWidth = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.EnableAppearanceEvenRow = true;
        _view.OptionsSelection.EnableAppearanceFocusedCell = false;
        _view.RowHeight = 30;
        _view.FocusedRowChanged += (_, _) => ShowLines();

        var bar = new PanelControl { Dock = DockStyle.Top, Height = 40, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _lineTitle.Location = new Point(8, 10);
        _lineTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _lineTitle.Size = new Size(600, 22);
        _lineTitle.Appearance.Font = new Font("Segoe UI Semibold", 10F);
        _lineTitle.Appearance.ForeColor = Theme.Accent;
        bar.Controls.Add(_lineTitle);

        // The parts of the chosen order sit in a fixed-height panel at the bottom; the list takes the rest.
        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 280, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        bottom.Controls.Add(_lineGrid);
        bottom.Controls.Add(bar);
        // The bar was added last, so it is laid out first and sits above the lines.

        Controls.Add(bottom);
        Controls.Add(_grid);
        Controls.SetChildIndex(_grid, 0);
    }

    // ---------------------------------------------------------------- showing

    private void Reload(int? selectId = null)
    {
        int? keep = selectId ?? Selected()?.Id;

        Ui.Run(() =>
        {
            _list = _orders.GetAll().ToList();
            var rows = _list.Select(o => new OrderRow(o)).ToList();
            _grid.DataSource = rows;
            _count.Text = $"{rows.Count} iş emri";

            Style();
            if (keep != null)
            {
                int row = _list.FindIndex(o => o.Id == keep);
                if (row >= 0)
                    _view.FocusedRowHandle = _view.GetRowHandle(row);
            }
            ShowLines();
        });
    }

    private void Style()
    {
        _view.PopulateColumns();
        if (_view.Columns.Count == 0)
            return;

        _view.Columns[nameof(OrderRow.Id)].Visible = false;
        Column(_view, nameof(OrderRow.No), "No", 90);
        Column(_view, nameof(OrderRow.Date), "Tarih", 160);
        Column(_view, nameof(OrderRow.Customer), "Müşteri", 240);
        Column(_view, nameof(OrderRow.Plate), "Plaka", 130);
        Column(_view, nameof(OrderRow.Car), "Araç", 240);
        Column(_view, nameof(OrderRow.Status), "Durum", 130);
        Column(_view, nameof(OrderRow.Total), "Toplam", 150);
        _view.Columns[nameof(OrderRow.Total)].AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
    }

    private void ShowLines()
    {
        WorkOrder? order = Selected();
        _lineTitle.Text = order == null ? "Seçili iş emrinin parçaları" : $"İş emri {order.Id:0000} - parçalar";

        var rows = order == null ? new List<LineRow>() : order.Lines.Select(l => new LineRow(l, order.HourlyRate)).ToList();
        _lineGrid.DataSource = rows;
        _lineView.PopulateColumns();
        if (_lineView.Columns.Count == 0)
            return;

        Column(_lineView, nameof(LineRow.Category), "Parça türü", 150);
        Column(_lineView, nameof(LineRow.Name), "Parça", 300);
        Column(_lineView, nameof(LineRow.Price), "Fiyat", 140);
        Column(_lineView, nameof(LineRow.Hours), "İşçilik (saat)", 130);
        Column(_lineView, nameof(LineRow.Labor), "İşçilik tutarı", 150);
        foreach (string right in new[] { nameof(LineRow.Price), nameof(LineRow.Hours), nameof(LineRow.Labor) })
            _lineView.Columns[right].AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
    }

    private static void Column(GridView view, string field, string caption, int width)
    {
        view.Columns[field].Caption = caption;
        view.Columns[field].Width = width;
    }

    private WorkOrder? Selected()
    {
        if (_view.GetFocusedRow() is not OrderRow row)
            return null;
        return _list.FirstOrDefault(o => o.Id == row.Id);
    }

    // ---------------------------------------------------------------- actions

    // Applies one step of the order's life (approve, complete, cancel) and saves the new status.
    private void Change(Action<WorkOrder> step)
    {
        WorkOrder? order = Selected();
        if (order == null)
        {
            Ui.Info("Önce listeden bir iş emri seçin.");
            return;
        }

        Ui.Run(() =>
        {
            step(order);
            _orders.UpdateStatus(order);
        });

        // Read the list again either way, so the screen always shows what is really saved.
        Reload(order.Id);
    }

    private void MakePdf()
    {
        WorkOrder? order = Selected();
        if (order == null)
        {
            Ui.Info("Önce listeden bir iş emri seçin.");
            return;
        }

        WorkOrderReport.SaveWithDialog(this, order);
    }

    private void DeleteSelected()
    {
        WorkOrder? order = Selected();
        if (order == null)
        {
            Ui.Info("Önce listeden bir iş emri seçin.");
            return;
        }

        if (!Ui.Confirm($"İş emri {order.Id:0000} silinsin mi?\nBu işlem geri alınamaz."))
            return;

        if (Ui.Run(() => _orders.Delete(order.Id)))
            Reload();
    }

    // ---------------------------------------------------------------- grid rows

    private sealed class OrderRow
    {
        public int Id { get; }
        public string No { get; }
        public string Date { get; }
        public string Customer { get; }
        public string Plate { get; }
        public string Car { get; }
        public string Status { get; }
        public string Total { get; }

        public OrderRow(WorkOrder order)
        {
            Id = order.Id;
            No = order.Id.ToString("0000");
            Date = order.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            Customer = order.CustomerVehicle?.Customer?.FullName ?? "";
            Plate = order.CustomerVehicle?.Plate ?? "";
            Car = order.CustomerVehicle?.Vehicle?.Model ?? "";
            Status = Names.Of(order.Status);
            Total = order.GrandTotal.ToString("C2", Turkish);
        }
    }

    private sealed class LineRow
    {
        public string Category { get; }
        public string Name { get; }
        public string Price { get; }
        public string Hours { get; }
        public string Labor { get; }

        public LineRow(WorkOrderLine line, decimal hourlyRate)
        {
            Category = Names.Of(line.Category);
            Name = line.PartName;
            Price = line.Price.ToString("C2", Turkish);
            Hours = line.LaborHours.ToString("0.##", Turkish);
            Labor = (line.LaborHours * hourlyRate).ToString("C2", Turkish);
        }
    }
}
