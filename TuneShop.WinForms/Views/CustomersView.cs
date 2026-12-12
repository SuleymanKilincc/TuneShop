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

    private readonly GridControl _grid = new GridControl();
    private readonly GridView _view = new GridView();
    private readonly TextEdit _search = new TextEdit();
    private readonly LabelControl _count = new LabelControl();
    private readonly System.Windows.Forms.Timer _searchDelay = new System.Windows.Forms.Timer { Interval = 250 };

    public CustomersView() : this(new CustomerRepository())
    {
    }

    public CustomersView(ICustomerRepository customers)
    {
        _customers = customers;
        BuildToolbar();
        BuildGrid();

        _searchDelay.Tick += (_, _) =>
        {
            _searchDelay.Stop();
            Reload();
        };
        Load += (_, _) => Reload();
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

        // The container is added first so the toolbar (added before) keeps its place at the top.
        Controls.Add(_grid);
        Controls.SetChildIndex(_grid, 0);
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
