using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The customer list with search, add, edit and delete.
public class CustomersView : XtraUserControl
{
    private readonly ICustomerRepository _customers;

    private readonly ICustomerVehicleRepository _cars;
    private readonly IVehicleRepository _models;

    private readonly GridControl _grid = new GridControl();
    private readonly GridView _view = new GridView();
    private readonly GridControl _carGrid;
    private readonly GridView _carView;
    private readonly LabelControl _carTitle = new LabelControl();
    private readonly TextEdit _search = new TextEdit();
    private readonly LabelControl _count = new LabelControl();
    private readonly System.Windows.Forms.Timer _searchDelay = new System.Windows.Forms.Timer { Interval = 250 };

    public CustomersView() : this(new CustomerRepository(), new CustomerVehicleRepository(), new VehicleRepository())
    {
    }

    public CustomersView(ICustomerRepository customers, ICustomerVehicleRepository cars, IVehicleRepository models)
    {
        _customers = customers;
        _cars = cars;
        _models = models;
        (_carGrid, _carView) = Ui.CreateGrid();

        BuildToolbar();
        BuildGrid();
        BuildCarPanel();

        _searchDelay.Tick += (_, _) =>
        {
            _searchDelay.Stop();
            Reload();
        };
        Load += (_, _) => Reload();
        // Car models may have been edited on another screen since the last visit.
        VisibleChanged += (_, _) =>
        {
            if (Visible && IsHandleCreated)
                Reload();
        };
    }

    private void BuildToolbar()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        var add = new SimpleButton { Text = "Yeni müşteri", Size = new Size(130, 34), Location = new Point(16, 11) };
        var edit = new SimpleButton { Text = "Düzenle", Size = new Size(110, 34), Location = new Point(156, 11) };
        var delete = new SimpleButton { Text = "Sil", Size = new Size(90, 34), Location = new Point(276, 11) };
        add.Click += (_, _) => AddCustomer();
        edit.Click += (_, _) => EditSelected();
        delete.Click += (_, _) => DeleteSelected();

        _search.Properties.NullValuePrompt = "Ad veya telefon ara...";
        _search.Properties.NullValuePromptShowForEmptyValue = true;
        _search.Size = new Size(260, 28);
        _search.Location = new Point(400, 14);
        _search.TextChanged += (_, _) =>
        {
            // Wait until the person stops typing, so every letter does not hit the database.
            _searchDelay.Stop();
            _searchDelay.Start();
        };

        _count.Location = new Point(680, 19);
        _count.AutoSizeMode = LabelAutoSizeMode.None;
        _count.Size = new Size(200, 22);

        bar.Controls.AddRange(new Control[] { add, edit, delete, _search, _count });
        Controls.Add(bar);
    }

    private void BuildGrid()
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
        _view.DoubleClick += (_, _) => EditSelected();

        // Show phone numbers and dates the way people write them.
        _view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(Customer.Phone) && e.Value is string phone && phone.Length == 11)
                e.DisplayText = $"{phone[..4]} {phone[4..7]} {phone[7..9]} {phone[9..]}";
            else if (e.Column.FieldName == nameof(Customer.CreatedAt) && e.Value is DateTime created)
                e.DisplayText = created.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        };

        _view.FocusedRowChanged += (_, _) => ShowCars();
    }

    // Under the customers: the cars of the selected customer, with add and remove.
    private void BuildCarPanel()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 52, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _carTitle.Location = new Point(8, 16);
        _carTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _carTitle.Size = new Size(380, 22);
        _carTitle.Appearance.Font = new Font("Segoe UI Semibold", 10F);
        _carTitle.Appearance.ForeColor = Theme.Accent;

        SimpleButton add = Ui.Button("Araç ekle", 400, 120);
        SimpleButton remove = Ui.Button("Aracı sil", 530, 120);
        add.Location = new Point(400, 9);
        remove.Location = new Point(530, 9);
        add.Click += (_, _) => AddCar();
        remove.Click += (_, _) => RemoveCar();
        bar.Controls.AddRange(new Control[] { _carTitle, add, remove });

        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 300,
            // The customer list keeps its height; the cars below take what is left.
            FixedPanel = SplitFixedPanel.Panel1
        };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_carGrid);
        split.Panel2.Controls.Add(bar);
        // The bar was added last, so it is laid out first and sits above the car grid.

        Controls.Add(split);
        Controls.SetChildIndex(split, 0);
    }

    private void ShowCars()
    {
        Customer? customer = Selected();
        _carTitle.Text = customer == null ? "Müşterinin araçları" : $"{customer.FullName} - araçları";

        var rows = new List<CarRow>();
        if (customer != null)
            Ui.Run(() => rows = _cars.GetByCustomer(customer.Id).Select(c => new CarRow(c)).ToList());

        _carGrid.DataSource = rows;
        _carView.PopulateColumns();
        if (_carView.Columns.Count == 0)
            return;
        _carView.Columns[nameof(CarRow.Id)].Visible = false;
        _carView.Columns[nameof(CarRow.Plate)].Caption = "Plaka";
        _carView.Columns[nameof(CarRow.Model)].Caption = "Model";
        _carView.Columns[nameof(CarRow.Year)].Caption = "Yıl";
        _carView.Columns[nameof(CarRow.Horsepower)].Caption = "Güç (hp)";
        _carView.Columns[nameof(CarRow.Plate)].Width = 140;
        _carView.Columns[nameof(CarRow.Model)].Width = 240;
        _carView.Columns[nameof(CarRow.Year)].Width = 80;
        _carView.Columns[nameof(CarRow.Horsepower)].Width = 100;
    }

    private void AddCar()
    {
        Customer? customer = Selected();
        if (customer == null)
        {
            Ui.Info("Önce listeden bir müşteri seçin.");
            return;
        }

        IReadOnlyList<Vehicle> models = new List<Vehicle>();
        if (!Ui.Run(() => models = _models.GetAll()))
            return;

        using var dialog = new CarEditForm(customer.Id, models);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        CustomerVehicle saved = dialog.Saved;
        if (Ui.Run(() => _cars.Add(saved)))
            ShowCars();
    }

    private void RemoveCar()
    {
        if (_carView.GetFocusedRow() is not CarRow car)
        {
            Ui.Info("Önce listeden bir araç seçin.");
            return;
        }

        if (!Ui.Confirm($"{car.Plate} plakalı araç silinsin mi?\nRandevuları da silinir."))
            return;

        if (Ui.Run(() => _cars.Delete(car.Id)))
            ShowCars();
    }

    private sealed class CarRow
    {
        public int Id { get; }
        public string Plate { get; }
        public string Model { get; }
        public int Year { get; }
        public int Horsepower { get; }

        public CarRow(CustomerVehicle car)
        {
            Id = car.Id;
            Plate = car.Plate;
            Model = car.Vehicle?.Model ?? "";
            Year = car.Vehicle?.Year ?? 0;
            Horsepower = car.Vehicle?.Horsepower ?? 0;
        }
    }

    private void Reload(int? selectId = null)
    {
        int? keep = selectId ?? Selected()?.Id;

        Ui.Run(() =>
        {
            List<Customer> list = _customers.Search(_search.Text).ToList();
            _grid.DataSource = list;
            _count.Text = $"{list.Count} müşteri";

            Style(list);
            if (keep != null)
            {
                int row = list.FindIndex(c => c.Id == keep);
                if (row >= 0)
                    _view.FocusedRowHandle = _view.GetRowHandle(row);
            }
            ShowCars();
        });
    }

    private void Style(List<Customer> list)
    {
        _view.PopulateColumns();
        _view.Columns[nameof(Customer.Id)].Visible = false;
        _view.Columns[nameof(Customer.FullName)].Caption = "Ad soyad";
        _view.Columns[nameof(Customer.Phone)].Caption = "Telefon";
        _view.Columns[nameof(Customer.Email)].Caption = "E-posta";
        _view.Columns[nameof(Customer.CreatedAt)].Caption = "Kayıt tarihi";
        _view.Columns[nameof(Customer.FullName)].Width = 260;
        _view.Columns[nameof(Customer.Phone)].Width = 170;
        _view.Columns[nameof(Customer.Email)].Width = 300;
        _view.Columns[nameof(Customer.CreatedAt)].Width = 170;
    }

    private Customer? Selected() => _view.GetFocusedRow() as Customer;

    private void AddCustomer()
    {
        using var dialog = new CustomerEditForm(null, PhoneTaken(null));
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Customer saved = dialog.Saved;
        if (Ui.Run(() => _customers.Add(saved)))
            Reload(saved.Id);
    }

    private void EditSelected()
    {
        Customer? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir müşteri seçin.");
            return;
        }

        // Work on a copy so pressing Cancel changes nothing in the list.
        Customer? copy = null;
        if (!Ui.Run(() => copy = _customers.GetById(current.Id)) || copy == null)
            return;

        using var dialog = new CustomerEditForm(copy, PhoneTaken(copy.Id));
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Customer saved = dialog.Saved;
        if (Ui.Run(() => _customers.Update(saved)))
            Reload(saved.Id);
    }

    private void DeleteSelected()
    {
        Customer? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir müşteri seçin.");
            return;
        }

        if (!Ui.Confirm($"{current.FullName} silinsin mi?\nMüşterinin kayıtlı araçları da silinir."))
            return;

        if (Ui.Run(() => _customers.Delete(current.Id)))
            Reload();
    }

    // Does another customer already have this number? (The one being edited does not count.)
    private Func<string, bool> PhoneTaken(int? ownId) => digits =>
    {
        bool taken = false;
        Ui.Run(() => taken = _customers.GetAll().Any(c => c.Phone == digits && c.Id != ownId));
        return taken;
    };
}
