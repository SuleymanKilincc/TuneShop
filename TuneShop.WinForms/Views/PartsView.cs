using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using TuneShop.Core.Enums;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The parts the shop sells, with a filter by kind and add, edit and delete.
public class PartsView : XtraUserControl
{
    private const string AllKinds = "Tüm parçalar";

    private readonly IPartRepository _parts;

    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly ComboBoxEdit _filter = new ComboBoxEdit();
    private readonly LabelControl _count = new LabelControl();

    public PartsView() : this(new PartRepository())
    {
    }

    public PartsView(IPartRepository parts)
    {
        _parts = parts;
        (_grid, _view) = Ui.CreateGrid();

        BuildToolbar();
        Controls.Add(_grid);
        Controls.SetChildIndex(_grid, 0);

        _view.DoubleClick += (_, _) => EditSelected();
        Load += (_, _) => Reload();
    }

    private void BuildToolbar()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        _filter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _filter.Properties.Items.Add(AllKinds);
        _filter.Properties.Items.AddRange(Enum.GetValues<PartCategory>().Select(Names.Of).ToArray());
        _filter.SelectedIndex = 0;
        _filter.Size = new Size(200, 28);
        _filter.Location = new Point(16, 14);
        _filter.SelectedIndexChanged += (_, _) => Reload();

        SimpleButton add = Ui.Button("Yeni parça", 236, 120);
        SimpleButton edit = Ui.Button("Düzenle", 366, 110);
        SimpleButton delete = Ui.Button("Sil", 486, 90);
        add.Click += (_, _) => AddPart();
        edit.Click += (_, _) => EditSelected();
        delete.Click += (_, _) => DeleteSelected();

        _count.Location = new Point(600, 19);
        _count.AutoSizeMode = LabelAutoSizeMode.None;
        _count.Size = new Size(200, 22);

        bar.Controls.AddRange(new Control[] { _filter, add, edit, delete, _count });
        Controls.Add(bar);
    }

    // Index 0 is "all"; after that the kinds follow in the order of the PartCategory enum.
    private PartCategory? SelectedCategory() =>
        _filter.SelectedIndex <= 0 ? null : Enum.GetValues<PartCategory>()[_filter.SelectedIndex - 1];

    private void Reload(int? selectId = null)
    {
        int? keep = selectId ?? Selected()?.Id;

        Ui.Run(() =>
        {
            PartCategory? category = SelectedCategory();
            IReadOnlyList<Part> parts = category == null ? _parts.GetAll() : _parts.GetByCategory(category.Value);
            var rows = parts.OrderBy(p => p.Category).ThenBy(p => p.Name).Select(p => new PartRow(p)).ToList();

            _grid.DataSource = rows;
            _count.Text = $"{rows.Count} parça";

            _view.PopulateColumns();
            Column(nameof(PartRow.Category), "Parça", 150, null);
            Column(nameof(PartRow.Name), "Ad", 300, null);
            Column(nameof(PartRow.Price), "Fiyat", 110, "n0");
            Column(nameof(PartRow.Weight), "Ağırlık (kg)", 110, "n1");
            Column(nameof(PartRow.LaborHours), "İşçilik (saat)", 120, "n1");
            Column(nameof(PartRow.Score), "Performans puanı", 140, null);

            if (keep != null)
            {
                int row = rows.FindIndex(r => r.Id == keep);
                if (row >= 0)
                    _view.FocusedRowHandle = _view.GetRowHandle(row);
            }
        });
    }

    private void Column(string field, string caption, int width, string? format)
    {
        var column = _view.Columns[field];
        column.Caption = caption;
        column.Width = width;
        if (format != null)
        {
            column.DisplayFormat.FormatType = FormatType.Numeric;
            column.DisplayFormat.FormatString = format;
        }
    }

    private Part? Selected() => (_view.GetFocusedRow() as PartRow)?.Part;

    private void AddPart()
    {
        PartCategory? kind = SelectedCategory();
        if (kind == null)
        {
            using var picker = new CategoryPickerForm();
            if (picker.ShowDialog(this) != DialogResult.OK)
                return;
            kind = picker.Chosen;
        }

        using var dialog = new PartEditForm(NewPart.Create(kind.Value), isNew: true);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Part saved = dialog.Saved;
        if (Ui.Run(() => _parts.Add(saved)))
            Reload(saved.Id);
    }

    private void EditSelected()
    {
        Part? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir parça seçin.");
            return;
        }

        // A fresh copy, so pressing Cancel changes nothing in the list.
        Part? copy = null;
        if (!Ui.Run(() => copy = _parts.GetById(current.Id)) || copy == null)
            return;

        using var dialog = new PartEditForm(copy, isNew: false);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Saved == null)
            return;

        Part saved = dialog.Saved;
        if (Ui.Run(() => _parts.Update(saved)))
            Reload(saved.Id);
    }

    private void DeleteSelected()
    {
        Part? current = Selected();
        if (current == null)
        {
            Ui.Info("Önce listeden bir parça seçin.");
            return;
        }

        if (!Ui.Confirm($"{current.Name} silinsin mi?"))
            return;

        if (Ui.Run(() => _parts.Delete(current.Id)))
            Reload();
    }

    private sealed class PartRow
    {
        [Browsable(false)]
        public Part Part { get; }
        [Browsable(false)]
        public int Id => Part.Id;
        public string Category => Names.Of(Part.Category);
        public string Name => Part.Name;
        public decimal Price => Part.Price;
        public double Weight => Part.Weight;
        public decimal LaborHours => Part.LaborHours;

        // Paint and the like do not change how the car drives, so they have no score.
        public int? Score { get; }

        public PartRow(Part part)
        {
            Part = part;
            Score = part is CosmeticPart ? null : part.CalculateScore();
        }
    }
}
