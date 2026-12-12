using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The workshop screen: pick a car, fit parts, and watch the price and the performance change.
// Nothing here is calculated by the screen; it asks Build and BuildSummary and shows the answer.
public class TuningView : XtraUserControl
{
    private const string NoCustomer = "(Müşterisiz - katalogdan)";

    // Money is shown the Turkish way (₺48.600) whatever language Windows is set to.
    private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");

    private readonly ICustomerRepository _customers;
    private readonly ICustomerVehicleRepository _cars;
    private readonly IVehicleRepository _models;
    private readonly IPartRepository _parts;

    // The choices in the two drop-downs, in the same order as their items.
    private List<Customer> _customerList = new List<Customer>();
    private List<(string Label, int VehicleId)> _carChoices = new List<(string, int)>();

    private Build? _build;
    private BuildSummary? _stock;
    private DynoCurve? _stockCurve;
    private List<Part> _catalog = new List<Part>();

    private readonly ComboBoxEdit _customer = new ComboBoxEdit();
    private readonly ComboBoxEdit _car = new ComboBoxEdit();
    private readonly SpinEdit _rate = new SpinEdit();

    private readonly GridControl _slotGrid;
    private readonly GridView _slotView;
    private readonly GridControl _candidateGrid;
    private readonly GridView _candidateView;
    private readonly GridControl _statGrid;
    private readonly GridView _statView;

    private readonly LabelControl _class = new LabelControl();
    private readonly LabelControl _index = new LabelControl();
    private readonly Dictionary<string, LabelControl> _cost = new Dictionary<string, LabelControl>();
    private readonly MemoEdit _problems = new MemoEdit();
    private readonly DynoView _dyno = new DynoView();

    private bool _loading;

    public TuningView() : this(new CustomerRepository(), new CustomerVehicleRepository(), new VehicleRepository(), new PartRepository())
    {
    }

    public TuningView(ICustomerRepository customers, ICustomerVehicleRepository cars, IVehicleRepository models, IPartRepository parts)
    {
        _customers = customers;
        _cars = cars;
        _models = models;
        _parts = parts;
        (_slotGrid, _slotView) = Ui.CreateGrid();
        (_candidateGrid, _candidateView) = Ui.CreateGrid();
        (_statGrid, _statView) = Ui.CreateGrid();

        BuildBody();
        BuildSelectors();

        Load += (_, _) => LoadChoices();
    }

    // ---------------------------------------------------------------- layout

    private void BuildSelectors()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        _customer.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _customer.Size = new Size(250, 28);
        _customer.Location = new Point(16, 14);
        _customer.SelectedIndexChanged += (_, _) => FillCars();

        _car.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _car.Size = new Size(300, 28);
        _car.Location = new Point(280, 14);
        _car.SelectedIndexChanged += (_, _) => OpenCar();

        var rateCaption = new LabelControl { Text = "İşçilik ücreti (saat):", Location = new Point(610, 19) };
        _rate.Properties.MinValue = 0;
        _rate.Properties.MaxValue = 100000;
        _rate.Properties.EditMask = "n0";
        _rate.Properties.Increment = 50;
        _rate.Value = 500;
        _rate.Size = new Size(110, 28);
        _rate.Location = new Point(740, 14);
        _rate.EditValueChanged += (_, _) => ShowCost();

        SimpleButton reset = Ui.Button("Modifiyeleri sıfırla", 870, 170);
        reset.Click += (_, _) => ResetBuild();

        bar.Controls.AddRange(new Control[] { _customer, _car, rateCaption, _rate, reset });
        Controls.Add(bar);
    }

    private void BuildBody()
    {
        var main = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = true, SplitterPosition = 540, FixedPanel = SplitFixedPanel.Panel1 };
        BuildLeft(main.Panel1);
        BuildRight(main.Panel2);

        Controls.Add(main);
        Controls.SetChildIndex(main, 0);
    }

    // Left: the slots of the car, and the parts that fit the chosen slot.
    private void BuildLeft(Control panel)
    {
        _slotView.RowHeight = 26;
        _slotView.FocusedRowChanged += (_, _) => ShowCandidates();
        _slotView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(SlotRow.State) && _slotView.GetRow(e.RowHandle) is SlotRow { State: "Modifiye" })
                e.Appearance.ForeColor = Theme.Accent;
        };

        _candidateView.DoubleClick += (_, _) => Fit();

        var buttons = new PanelControl { Dock = DockStyle.Top, Height = 52, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        SimpleButton fit = Ui.Button("Tak", 8, 100);
        SimpleButton remove = Ui.Button("Fabrika parçasına dön", 118, 190);
        fit.Location = new Point(8, 9);
        remove.Location = new Point(118, 9);
        fit.Click += (_, _) => Fit();
        remove.Click += (_, _) => RemoveUpgrade();
        buttons.Controls.AddRange(new Control[] { fit, remove });

        var candidatesTitle = new LabelControl { Text = "Bu türde takılabilecek parçalar", Location = new Point(330, 17), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(200, 20) };
        buttons.Controls.Add(candidatesTitle);

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 440, FixedPanel = SplitFixedPanel.None };
        split.Panel1.Controls.Add(_slotGrid);
        split.Panel2.Controls.Add(_candidateGrid);
        split.Panel2.Controls.Add(buttons);
        panel.Controls.Add(split);
    }

    // Right: how the car performs, what it costs, and what is wrong with the combination.
    private void BuildRight(Control panel)
    {
        var problems = new GroupControl { Text = "Uyarılar", Dock = DockStyle.Bottom, Height = 74 };
        _problems.Dock = DockStyle.Fill;
        _problems.Properties.ReadOnly = true;
        _problems.Properties.ScrollBars = ScrollBars.Vertical;
        _problems.Properties.Appearance.ForeColor = Color.FromArgb(255, 120, 120);
        problems.Controls.Add(_problems);

        var cost = new GroupControl { Text = "Maliyet", Dock = DockStyle.Bottom, Height = 152 };
        var costTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12, 6, 12, 0) };
        costTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        costTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        foreach ((string key, string caption) in new[] { ("parts", "Parçalar"), ("hours", "İşçilik süresi"), ("labor", "İşçilik ücreti"), ("total", "TOPLAM") })
        {
            int row = costTable.RowStyles.Count;
            costTable.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
            var name = new LabelControl { Text = caption, Anchor = AnchorStyles.Left };
            var value = new LabelControl { Anchor = AnchorStyles.Right, AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(180, 22) };
            value.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            if (key == "total")
            {
                name.Appearance.Font = new Font("Segoe UI Semibold", 12F);
                value.Appearance.Font = new Font("Segoe UI Semibold", 13F);
                value.Appearance.ForeColor = Theme.Accent;
            }
            costTable.Controls.Add(name, 0, row);
            costTable.Controls.Add(value, 1, row);
            _cost[key] = value;
        }
        cost.Controls.Add(costTable);

        var performance = new GroupControl { Text = "Performans (fabrika ile karşılaştırma)", Dock = DockStyle.Fill };
        var rating = new PanelControl { Dock = DockStyle.Top, Height = 74, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _class.Location = new Point(14, 4);
        _class.AutoSizeMode = LabelAutoSizeMode.None;
        _class.Size = new Size(70, 66);
        _class.Appearance.Font = new Font("Segoe UI", 38F, FontStyle.Bold);
        _class.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _class.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _index.Location = new Point(96, 26);
        _index.AutoSizeMode = LabelAutoSizeMode.None;
        _index.Size = new Size(300, 26);
        _index.Appearance.Font = new Font("Segoe UI", 13F);
        rating.Controls.Add(_class);
        rating.Controls.Add(_index);

        _statView.RowHeight = 28;
        _statView.OptionsView.ColumnAutoWidth = true;
        _statView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(StatRow.Change) && _statView.GetRow(e.RowHandle) is StatRow { Better: bool better })
                e.Appearance.ForeColor = better ? Color.FromArgb(110, 200, 120) : Color.FromArgb(255, 120, 120);
        };
        performance.Controls.Add(_statGrid);
        performance.Controls.Add(rating);

        // Two tabs share the space above the cost: the comparison table, and the dyno with dials and curves.
        var tabs = new XtraTabControl { Dock = DockStyle.Fill };
        var summaryPage = tabs.TabPages.Add("Özet");
        var dynoPage = tabs.TabPages.Add("Dyno");
        summaryPage.Controls.Add(performance);
        _dyno.Dock = DockStyle.Fill;
        dynoPage.Controls.Add(_dyno);

        // The control added last is laid out first, so the cost ends up lowest, the warnings above it.
        panel.Controls.Add(tabs);
        panel.Controls.Add(problems);
        panel.Controls.Add(cost);
    }

    // ---------------------------------------------------------------- choosing the car

    private void LoadChoices()
    {
        Ui.Run(() =>
        {
            _catalog = _parts.GetAll().ToList();
            _customerList = _customers.GetAll().ToList();

            _loading = true;
            _customer.Properties.Items.Clear();
            _customer.Properties.Items.Add(NoCustomer);
            _customer.Properties.Items.AddRange(_customerList.Select(c => c.FullName).ToArray());
            _customer.SelectedIndex = 0;
            _loading = false;
            FillCars();
        });
    }

    // The second drop-down: the customer's cars, or every catalog model when there is no customer.
    private void FillCars()
    {
        if (_loading)
            return;

        Ui.Run(() =>
        {
            int index = _customer.SelectedIndex;
            if (index <= 0)
            {
                _carChoices = _models.GetAll().Select(v => ($"{v.Model} ({v.Year})", v.Id)).ToList();
            }
            else
            {
                _carChoices = _cars.GetByCustomer(_customerList[index - 1].Id)
                    .Select(c => ($"{c.Plate} - {c.Vehicle?.Model}", c.VehicleId))
                    .ToList();
            }

            _loading = true;
            _car.Properties.Items.Clear();
            _car.Properties.Items.AddRange(_carChoices.Select(c => c.Label).ToArray());
            _car.SelectedIndex = _carChoices.Count > 0 ? 0 : -1;
            _loading = false;
            OpenCar();
        });
    }

    private void OpenCar()
    {
        if (_loading)
            return;

        _build = null;
        _stock = null;
        _stockCurve = null;
        if (_car.SelectedIndex >= 0)
        {
            Ui.Run(() =>
            {
                Vehicle? vehicle = _models.GetById(_carChoices[_car.SelectedIndex].VehicleId);
                if (vehicle == null)
                    return;
                _build = new Build(vehicle);
                _stock = BuildSummary.From(new Build(vehicle));
                _stockCurve = CurveOf(new Build(vehicle));
            });
        }
        Redraw(true);
    }

    private void ResetBuild()
    {
        if (_build == null || _build.Upgrades.Count == 0)
            return;
        if (!Ui.Confirm("Tüm modifiyeler kaldırılsın ve araç fabrika haline dönsün mü?"))
            return;

        _build = new Build(_build.Vehicle);
        Redraw(false);
    }

    // ---------------------------------------------------------------- fitting parts

    private PartCategory? SelectedSlot() => (_slotView.GetFocusedRow() as SlotRow)?.Category;

    private Part? SelectedCandidate() => (_candidateView.GetFocusedRow() as CandidateRow)?.Part;

    private void Fit()
    {
        Part? part = SelectedCandidate();
        if (_build == null || part == null)
        {
            Ui.Info("Önce bir araç ve takılacak parça seçin.");
            return;
        }

        // The build refuses combinations that cannot work; its reason is shown as it is.
        if (Ui.Run(() =>
            {
                if (_build.Upgrades.Any(u => u.Category == part.Category))
                    _build.ReplacePart(part);
                else
                    _build.AddPart(part);
            }))
        {
            Redraw(false);
        }
    }

    private void RemoveUpgrade()
    {
        PartCategory? slot = SelectedSlot();
        Part? upgrade = _build?.Upgrades.FirstOrDefault(u => u.Category == slot);
        if (_build == null || upgrade == null)
        {
            Ui.Info("Bu türde takılı bir modifiye parça yok.");
            return;
        }

        if (Ui.Run(() => _build.RemovePart(upgrade)))
            Redraw(false);
    }

    // ---------------------------------------------------------------- showing the result

    // Redraws everything from the build. firstSlot=true starts again from the first slot.
    private void Redraw(bool firstSlot)
    {
        PartCategory? keep = firstSlot ? null : SelectedSlot();

        ShowSlots(keep);
        ShowCandidates();
        ShowStats();
        ShowDyno();
        ShowCost();
        ShowProblems();
    }

    private void ShowSlots(PartCategory? keep)
    {
        var rows = new List<SlotRow>();
        if (_build != null)
        {
            foreach (PartCategory category in Enum.GetValues<PartCategory>())
                rows.Add(new SlotRow(category, _build));
        }

        _slotGrid.DataSource = rows;
        _slotView.PopulateColumns();
        if (_slotView.Columns.Count == 0)
            return;

        Style(_slotView, nameof(SlotRow.Name), "Parça türü", 120);
        Style(_slotView, nameof(SlotRow.Installed), "Takılı parça", 190);
        Style(_slotView, nameof(SlotRow.State), "Durum", 80);
        Style(_slotView, nameof(SlotRow.Price), "Fiyat", 100, true, "n0");

        int row = keep == null ? 0 : rows.FindIndex(r => r.Category == keep);
        if (row >= 0)
            _slotView.FocusedRowHandle = _slotView.GetRowHandle(row);
    }

    private void ShowCandidates()
    {
        PartCategory? slot = SelectedSlot();
        var rows = slot == null
            ? new List<CandidateRow>()
            : _catalog.Where(p => p.Category == slot).OrderBy(p => p.Price).Select(p => new CandidateRow(p)).ToList();

        _candidateGrid.DataSource = rows;
        _candidateView.PopulateColumns();
        if (_candidateView.Columns.Count == 0)
            return;

        Style(_candidateView, nameof(CandidateRow.Name), "Ad", 200);
        Style(_candidateView, nameof(CandidateRow.Price), "Fiyat", 80, true, "n0");
        Style(_candidateView, nameof(CandidateRow.Labor), "İşçilik (sa)", 90, true, "n1");
        Style(_candidateView, nameof(CandidateRow.Weight), "kg", 60);
        Style(_candidateView, nameof(CandidateRow.Effect), "Etkisi", 240);
    }

    private static void Style(GridView view, string field, string? caption, int width, bool visible = true, string? format = null)
    {
        var column = view.Columns[field];
        column.Visible = visible;
        if (caption != null)
            column.Caption = caption;
        if (visible)
            column.Width = width;
        if (format != null)
        {
            column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            column.DisplayFormat.FormatString = format;
        }
    }

    private void ShowStats()
    {
        var rows = new List<StatRow>();
        if (_build != null && _stock != null)
        {
            BuildSummary now = BuildSummary.From(_build);
            rows.Add(StatRow.Of("Güç (hp)", _stock.Horsepower, now.Horsepower, "0", higherIsBetter: true));
            rows.Add(StatRow.Of("Tork (Nm)", _stock.Torque, now.Torque, "0", true));
            rows.Add(StatRow.Of("Ağırlık (kg)", _stock.WeightKg, now.WeightKg, "0", false));
            rows.Add(StatRow.Of("0-100 km/s (sn)", _stock.ZeroToHundredSeconds, now.ZeroToHundredSeconds, "0.0", false));
            rows.Add(StatRow.Of("Maks. hız (km/s)", _stock.TopSpeedKmh, now.TopSpeedKmh, "0", true));
            rows.Add(StatRow.Of("Fren 100-0 (m)", _stock.BrakingMeters, now.BrakingMeters, "0.0", false));
            rows.Add(StatRow.Of("Yol tutuş (g)", _stock.Grip, now.Grip, "0.00", true));

            _class.Text = now.Rating.Class.ToString();
            _class.Appearance.ForeColor = ClassColor(now.Rating.Class);
            _index.Text = $"Performans indeksi {now.Rating.Index}";
        }
        else
        {
            _class.Text = "";
            _index.Text = "Bir araç seçin";
        }

        _statGrid.DataSource = rows;
        _statView.PopulateColumns();
        if (_statView.Columns.Count == 0)
            return;

        Style(_statView, nameof(StatRow.Name), " ", 150);
        Style(_statView, nameof(StatRow.Stock), "Fabrika", 90);
        Style(_statView, nameof(StatRow.Now), "Şimdi", 90);
        Style(_statView, nameof(StatRow.Change), "Fark", 90);
    }

    private void ShowDyno() => _dyno.Show(_stockCurve, _build == null ? null : CurveOf(_build));

    // A build that makes no power cannot be put on the dyno; that is shown as an empty panel.
    private static DynoCurve? CurveOf(Build build)
    {
        try
        {
            return DynoCalculator.Calculate(build);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private void ShowCost()
    {
        if (_build == null)
        {
            foreach (LabelControl label in _cost.Values)
                label.Text = "-";
            return;
        }

        decimal rate = _rate.Value;
        _cost["parts"].Text = _build.GetTotalPrice().ToString("C0", Turkish);
        _cost["hours"].Text = $"{_build.GetTotalLaborHours():0.#} saat";
        _cost["labor"].Text = _build.GetTotalLaborCost(rate).ToString("C0", Turkish);
        _cost["total"].Text = _build.GetGrandTotal(rate).ToString("C0", Turkish);
    }

    private void ShowProblems()
    {
        if (_build == null)
        {
            _problems.Text = "";
            return;
        }

        IReadOnlyList<string> problems = _build.GetProblems();
        _problems.Text = problems.Count == 0
            ? "Bu kombinasyonda sorun yok."
            : string.Join(Environment.NewLine, problems.Select(p => "• " + Translations.Of(p)));
    }

    private static Color ClassColor(PerformanceClass performanceClass) => performanceClass switch
    {
        PerformanceClass.D => Color.FromArgb(158, 158, 158),
        PerformanceClass.C => Color.FromArgb(76, 175, 80),
        PerformanceClass.B => Color.FromArgb(33, 150, 243),
        PerformanceClass.A => Color.FromArgb(255, 152, 0),
        PerformanceClass.S => Color.FromArgb(224, 64, 251),
        _ => Color.FromArgb(244, 67, 54)
    };

    // ---------------------------------------------------------------- rows of the grids

    private sealed class SlotRow
    {
        [Browsable(false)]
        public PartCategory Category { get; }
        public string Name => Names.Of(Category);
        public string Installed { get; }
        public string State { get; }
        public decimal? Price { get; }

        public SlotRow(PartCategory category, Build build)
        {
            Category = category;
            Part? upgrade = build.Upgrades.FirstOrDefault(u => u.Category == category);
            Part? installed = build.GetInstalledPart(category);

            Installed = installed?.Name ?? "-";
            State = upgrade != null ? "Modifiye" : installed != null ? "Fabrika" : "Yok";
            Price = upgrade?.Price;
        }
    }

    private sealed class CandidateRow
    {
        [Browsable(false)]
        public Part Part { get; }
        public string Name => Part.Name;
        public decimal Price => Part.Price;
        public decimal Labor => Part.LaborHours;
        public double Weight => Part.Weight;
        public string Effect { get; }

        public CandidateRow(Part part)
        {
            Part = part;
            Effect = Describe(part);
        }

        // What the part does to the car, in a few words.
        private static string Describe(Part part)
        {
            var effects = new List<string>();
            if (part is Engine engine)
                effects.Add($"{engine.Horsepower} hp / {engine.Torque} Nm");
            if (part is IPowerModifier power && power.PowerGainPercent != 0)
                effects.Add($"güç %{power.PowerGainPercent:+0.#;-0.#}");
            if (part is IHandlingModifier handling && handling.HandlingGainPercent != 0)
                effects.Add($"yol tutuş %{handling.HandlingGainPercent:+0.#;-0.#}");
            if (part is ITopSpeedModifier speed && speed.TopSpeedChangePercent != 0)
                effects.Add($"maks. hız %{speed.TopSpeedChangePercent:+0.#;-0.#}");
            if (part.RemovedWeight > 0)
                effects.Add($"-{part.RemovedWeight:0} kg");
            if (part is Tire tire)
                effects.Add($"tutunma {tire.GripCoefficient:0.00}");
            if (part is Brake brake)
                effects.Add($"frenleme {brake.StoppingFactor:0.00}");
            if (part is Transmission gearbox)
                effects.Add($"{gearbox.GearCount} vites");
            if (part is CosmeticPart)
                effects.Add("yalnızca görünüm");

            return effects.Count == 0 ? "-" : string.Join(", ", effects);
        }
    }

    private sealed class StatRow
    {
        public string Name { get; }
        public string Stock { get; }
        public string Now { get; }
        public string Change { get; }

        // True when the change is for the better; null when nothing changed.
        [Browsable(false)]
        public bool? Better { get; }

        private StatRow(string name, string stock, string now, string change, bool? better)
        {
            Name = name;
            Stock = stock;
            Now = now;
            Change = change;
            Better = better;
        }

        public static StatRow Of(string name, double? stock, double? now, string format, bool higherIsBetter)
        {
            if (stock == null || now == null)
                return new StatRow(name, stock?.ToString(format) ?? "-", now?.ToString(format) ?? "-", "", null);

            double diff = now.Value - stock.Value;
            // "Changed" means the two numbers look different as shown, so no "+0.0" noise.
            bool changed = stock.Value.ToString(format) != now.Value.ToString(format);
            string change = !changed ? "" : (diff > 0 ? "+" : "") + diff.ToString(format);
            bool? better = !changed ? null : (diff > 0) == higherIsBetter;
            return new StatRow(name, stock.Value.ToString(format), now.Value.ToString(format), change, better);
        }
    }
}
