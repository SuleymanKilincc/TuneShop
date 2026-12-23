using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.Utils.Animation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraTab;
using TuneShop.Core.Advisor;
using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The workshop screen: pick a car, fit parts, and watch the price and the performance change.
// Three columns that fit one window without scrolling: the kinds of part on the left, the parts
// of the chosen kind as cards in the middle, the result (performance, dyno, price) on the right.
// Nothing here is calculated by the screen; it asks Build and BuildSummary and shows the answer.
public class TuningView : XtraUserControl
{
    private const string NoCustomer = "(Müşterisiz - katalogdan)";

    // Money is shown the Turkish way (₺48.600) whatever language Windows is set to.
    private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");

    private static readonly Color Good = Color.FromArgb(110, 200, 120);
    private static readonly Color Bad = Color.FromArgb(255, 120, 120);
    private static readonly Color Muted = Color.FromArgb(150, 150, 150);

    // How each row of the comparison is written: power, torque, weight, 0-100, top speed, braking, grip.
    private static readonly string[] StatFormats = { "0", "0", "0", "0.0", "0", "0.0", "0.00" };

    private readonly ICustomerRepository _customers;
    private readonly ICustomerVehicleRepository _cars;
    private readonly IVehicleRepository _models;
    private readonly IPartRepository _parts;
    private readonly IWorkOrderRepository _orders;

    // The choices in the two drop-downs, in the same order as their items.
    private List<Customer> _customerList = new List<Customer>();
    private List<(string Label, int VehicleId, CustomerVehicle? Car)> _carChoices = new List<(string, int, CustomerVehicle?)>();

    private Build? _build;
    private BuildSummary? _stock;
    private DynoCurve? _stockCurve;
    private List<Part> _catalog = new List<Part>();
    private PartCategory? _slot;

    private readonly ComboBoxEdit _customer = new ComboBoxEdit();
    private readonly ComboBoxEdit _car = new ComboBoxEdit();
    private readonly SpinEdit _rate = new SpinEdit();

    private readonly ListBoxControl _slots = new ListBoxControl();
    private readonly LabelControl _slotTitle = new LabelControl();
    private readonly LabelControl _slotInfo = new LabelControl();
    private readonly SimpleButton _revert = new SimpleButton();
    private readonly XtraScrollableControl _cards = new XtraScrollableControl();

    private readonly LabelControl _class = new LabelControl();
    private readonly LabelControl _index = new LabelControl();
    private readonly List<LabelControl[]> _statCells = new List<LabelControl[]>();
    private readonly Dictionary<string, LabelControl> _cost = new Dictionary<string, LabelControl>();
    private readonly Dictionary<string, LabelControl> _costName = new Dictionary<string, LabelControl>();
    private readonly LabelControl _problems = new LabelControl();
    private readonly DynoView _dyno = new DynoView();
    private readonly CarView _garage = new CarView();
    private readonly XtraTabControl _tabs = new XtraTabControl { Dock = DockStyle.Fill };
    private readonly LabelControl _garageTitle = new LabelControl();
    private readonly AdvisorView _advisor;

    // Numbers that run to their new value instead of jumping.
    private readonly Dictionary<string, NumberTween> _costTween = new Dictionary<string, NumberTween>();
    private readonly List<NumberTween> _nowTween = new List<NumberTween>();

    private bool _loading;
    private bool _choicesLoaded;
    private bool _syncing;
    private bool _animate = true;

    public TuningView() : this(new CustomerRepository(), new CustomerVehicleRepository(), new VehicleRepository(), new PartRepository(), new WorkOrderRepository())
    {
    }

    public TuningView(ICustomerRepository customers, ICustomerVehicleRepository cars, IVehicleRepository models, IPartRepository parts, IWorkOrderRepository orders)
    {
        _customers = customers;
        _cars = cars;
        _models = models;
        _parts = parts;
        _orders = orders;
        _advisor = new AdvisorView(() => _build, () => _catalog, () => _rate.Value, ApplyAdvisedBuild);

        BuildBody();
        BuildSelectors();

        Load += (_, _) => LoadChoices();

        // The screen is kept between visits, so customers, cars and parts changed elsewhere are read again.
        VisibleChanged += (_, _) =>
        {
            if (Visible && _choicesLoaded)
                RefreshChoices();
        };
    }

    // ---------------------------------------------------------------- layout

    // The bar on top: whose car, which car, the hourly rate and the reset button.
    private void BuildSelectors()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(12, 14, 12, 0),
            WrapContents = false
        };

        _customer.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _customer.Width = 230;
        _customer.Margin = new Padding(0, 0, 10, 0);
        _customer.SelectedIndexChanged += (_, _) => FillCars();

        _car.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _car.Width = 280;
        _car.Margin = new Padding(0, 0, 24, 0);
        _car.SelectedIndexChanged += (_, _) => OpenCar();

        var rateCaption = new LabelControl { Text = "İşçilik ücreti (saat):", Margin = new Padding(0, 5, 8, 0) };
        _rate.Properties.MinValue = 0;
        _rate.Properties.MaxValue = 100000;
        _rate.Properties.EditMask = "n0";
        _rate.Properties.Increment = 50;
        _rate.Value = 500;
        _rate.Width = 100;
        _rate.Margin = new Padding(0, 0, 24, 0);
        _rate.EditValueChanged += (_, _) => ShowCost();

        var reset = new SimpleButton { Text = "Modifiyeleri sıfırla", Size = new Size(160, 28) };
        reset.Click += (_, _) => ResetBuild();

        var quote = new SimpleButton { Text = "Teklif oluştur", Size = new Size(140, 28), Margin = new Padding(10, 0, 0, 0) };
        quote.Click += (_, _) => SaveQuote();

        bar.Controls.AddRange(new Control[] { _customer, _car, rateCaption, _rate, reset, quote });
        Controls.Add(bar);
    }

    private void BuildBody()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(12, 0, 0, 12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 215));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildSlotList(), 0, 0);
        root.Controls.Add(BuildPartColumn(), 1, 0);
        root.Controls.Add(BuildResultColumn(), 2, 0);

        Controls.Add(root);
        Controls.SetChildIndex(root, 0);
    }

    // Left: the fifteen kinds of part as one tall list; the state of each is written beside its name.
    private Control BuildSlotList()
    {
        _slots.Dock = DockStyle.Fill;
        _slots.Margin = new Padding(0, 0, 12, 0);
        _slots.ItemHeight = 36;
        _slots.BorderStyle = BorderStyles.NoBorder;
        foreach (PartCategory category in Enum.GetValues<PartCategory>())
            _slots.Items.Add(category);

        _slots.DrawItem += DrawSlot;
        _slots.SelectedIndexChanged += (_, _) =>
        {
            if (_syncing)
                return;
            _slot = _slots.SelectedIndex >= 0 ? (PartCategory)_slots.SelectedItem : null;
            ShowCandidates(slide: true);
            ShowGarageForCosmetic();
        };
        return _slots;
    }

    private void DrawSlot(object? sender, ListBoxDrawItemEventArgs e)
    {
        e.Handled = true;
        if (e.Item is not PartCategory category)
            return;

        bool selected = (e.State & DrawItemState.Selected) != 0;
        Rectangle r = e.Bounds;
        Graphics g = e.Cache.Graphics;

        using (var back = new SolidBrush(selected ? Color.FromArgb(60, 60, 60) : Color.FromArgb(38, 38, 38)))
            g.FillRectangle(back, r.X, r.Y + 1, r.Width, r.Height - 2);
        if (selected)
        {
            using var bar = new SolidBrush(Theme.Accent);
            g.FillRectangle(bar, r.X, r.Y + 1, 4, r.Height - 2);
        }

        // A dot at the right edge: orange when the part is a modification, grey when it is the factory
        // part, nothing when the car has no such part.
        bool upgrade = _build != null && _build.Upgrades.Any(u => u.Category == category);
        bool installed = _build != null && _build.GetInstalledPart(category) != null;

        Color iconColor = upgrade || selected ? Theme.Accent : Color.FromArgb(170, 170, 170);
        g.DrawImage(Icons.Get(Icons.Of(category), 20, iconColor), r.X + 14, r.Y + (r.Height - 20) / 2, 20, 20);

        using var nameFont = new Font("Segoe UI", 10F, selected || upgrade ? FontStyle.Bold : FontStyle.Regular);
        TextRenderer.DrawText(g, Names.Of(category), nameFont, new Rectangle(r.X + 42, r.Y, r.Width - 70, r.Height),
            upgrade ? Theme.Accent : Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

        if (installed)
        {
            using var dot = new SolidBrush(upgrade ? Theme.Accent : Color.FromArgb(110, 110, 110));
            g.FillEllipse(dot, r.Right - 26, r.Y + (r.Height - 10) / 2, 10, 10);
        }
    }

    // Middle: what is fitted in the chosen slot, and the parts that can go there as cards.
    private Control BuildPartColumn()
    {
        var column = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };

        _cards.Dock = DockStyle.Fill;

        var header = new Panel { Dock = DockStyle.Top, Height = 78 };
        _slotTitle.Location = new Point(0, 0);
        _slotTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _slotTitle.Size = new Size(300, 34);
        _slotTitle.Appearance.Font = new Font("Segoe UI Semibold", 17F);
        _slotTitle.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _slotInfo.Location = new Point(0, 36);
        _slotInfo.AutoSizeMode = LabelAutoSizeMode.None;
        _slotInfo.Size = new Size(300, 36);
        _slotInfo.Appearance.ForeColor = Muted;
        _slotInfo.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _slotInfo.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

        _revert.Text = "Fabrika parçasına dön";
        _revert.Size = new Size(170, 30);
        _revert.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _revert.Click += (_, _) => RemoveUpgrade();
        header.Resize += (_, _) =>
        {
            _slotTitle.Width = header.Width - 180;
            _slotInfo.Width = header.Width;
            _revert.Location = new Point(header.Width - _revert.Width, 2);
        };

        header.Controls.Add(_slotTitle);
        header.Controls.Add(_slotInfo);
        header.Controls.Add(_revert);

        column.Controls.Add(_cards);
        column.Controls.Add(header);
        return column;
    }

    // Right: how the car performs (summary and dyno in two tabs), the warnings and the price,
    // the last two always in view.
    private Control BuildResultColumn()
    {
        var column = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };

        XtraTabPage garagePage = _tabs.TabPages.Add("Garaj");
        XtraTabPage summaryPage = _tabs.TabPages.Add("Özet");
        XtraTabPage dynoPage = _tabs.TabPages.Add("Dyno");
        XtraTabPage advisorPage = _tabs.TabPages.Add("Danışman");
        _advisor.Dock = DockStyle.Fill;
        advisorPage.Controls.Add(_advisor);
        garagePage.Controls.Add(BuildGarage());
        summaryPage.Controls.Add(BuildStats());
        summaryPage.Controls.Add(BuildRating());
        _dyno.Dock = DockStyle.Fill;
        dynoPage.Controls.Add(_dyno);

        var problems = new GroupControl { Text = "Uyarılar", Dock = DockStyle.Bottom, Height = 70 };
        _problems.Dock = DockStyle.Fill;
        _problems.AutoSizeMode = LabelAutoSizeMode.None;
        _problems.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _problems.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _problems.Padding = new Padding(6, 4, 6, 0);
        problems.Controls.Add(_problems);

        var cost = new GroupControl { Text = "Maliyet", Dock = DockStyle.Bottom, Height = 124 };
        var costTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(10, 2, 10, 0) };
        costTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        costTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        foreach ((string key, string caption) in new[] { ("parts", "Parçalar"), ("labor", "İşçilik"), ("total", "TOPLAM") })
        {
            int row = costTable.RowStyles.Count;
            costTable.RowStyles.Add(new RowStyle(SizeType.Percent, key == "total" ? 40 : 30));
            var name = new LabelControl { Text = caption, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _costName[key] = name;
            name.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            var value = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            value.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            value.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            if (key == "total")
            {
                name.Appearance.Font = new Font("Segoe UI Semibold", 12F);
                value.Appearance.Font = new Font("Segoe UI Semibold", 14F);
                value.Appearance.ForeColor = Theme.Accent;
            }
            costTable.Controls.Add(name, 0, row);
            costTable.Controls.Add(value, 1, row);
            _cost[key] = value;
        }
        cost.Controls.Add(costTable);

        // The control added last is laid out first, so the price ends up lowest, the warnings above it.
        column.Controls.Add(_tabs);
        column.Controls.Add(problems);
        column.Controls.Add(cost);

        foreach (string key in new[] { "parts", "labor", "total" })
        {
            string k = key;
            _costTween[k] = new NumberTween(_cost[k], v => ((decimal)v).ToString("C0", Turkish));
        }
        return column;
    }

    // The car on its stage, with its name and the class letter under it. It is the first tab so the
    // look of the car is the first thing seen when a paint, wheel or spoiler is chosen.
    private Control BuildGarage()
    {
        var page = new Panel { Dock = DockStyle.Fill };
        _garage.Dock = DockStyle.Fill;

        _garageTitle.Dock = DockStyle.Bottom;
        _garageTitle.Height = 40;
        _garageTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _garageTitle.Appearance.Font = new Font("Segoe UI Semibold", 13F);
        _garageTitle.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _garageTitle.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        page.Controls.Add(_garage);
        page.Controls.Add(_garageTitle);
        return page;
    }

    // The performance class as a big letter, with the index beside it.
    private Control BuildRating()
    {
        var rating = new Panel { Dock = DockStyle.Top, Height = 84 };
        _class.Location = new Point(10, 6);
        _class.AutoSizeMode = LabelAutoSizeMode.None;
        _class.Size = new Size(80, 72);
        _class.Appearance.Font = new Font("Segoe UI", 40F, FontStyle.Bold);
        _class.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _class.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _index.Location = new Point(104, 28);
        _index.AutoSizeMode = LabelAutoSizeMode.None;
        _index.Size = new Size(320, 30);
        _index.Appearance.Font = new Font("Segoe UI", 13F);
        rating.Controls.Add(_class);
        rating.Controls.Add(_index);
        return rating;
    }

    // The comparison table: one row per figure, factory / now / difference.
    private Control BuildStats()
    {
        string[] rows = { "Güç (hp)", "Tork (Nm)", "Ağırlık (kg)", "0-100 km/s (sn)", "Maks. hız (km/s)", "Fren 100-0 (m)", "Yol tutuş (g)" };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = rows.Length + 1, Padding = new Padding(10, 0, 10, 4) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        for (int i = 0; i < 3; i++)
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        for (int i = 0; i < rows.Length; i++)
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows.Length));

        string[] headers = { "", "Fabrika", "Şimdi", "Fark" };
        for (int c = 0; c < 4; c++)
        {
            LabelControl header = Cell(headers[c], c);
            header.Appearance.ForeColor = Muted;
            table.Controls.Add(header, c, 0);
        }

        for (int r = 0; r < rows.Length; r++)
        {
            var cells = new LabelControl[4];
            for (int c = 0; c < 4; c++)
            {
                cells[c] = Cell(c == 0 ? rows[r] : "", c);
                table.Controls.Add(cells[c], c, r + 1);
            }
            cells[2].Appearance.Font = new Font("Segoe UI Semibold", 10.5F);
            _statCells.Add(cells);
            string format = StatFormats[r];
            _nowTween.Add(new NumberTween(cells[2], v => v.ToString(format)));
        }
        return table;
    }

    private static LabelControl Cell(string text, int column)
    {
        var label = new LabelControl { Text = text, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        label.Appearance.TextOptions.HAlignment = column == 0 ? HorzAlignment.Near : HorzAlignment.Far;
        return label;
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
            _choicesLoaded = true;
        });
    }

    // Reads the lists again and keeps the chosen car with the parts already fitted to it.
    private void RefreshChoices()
    {
        Ui.Run(() =>
        {
            int customerId = _customer.SelectedIndex > 0 ? _customerList[_customer.SelectedIndex - 1].Id : 0;
            int? carId = null, vehicleId = null;
            if (_car.SelectedIndex >= 0)
            {
                carId = _carChoices[_car.SelectedIndex].Car?.Id;
                vehicleId = _carChoices[_car.SelectedIndex].VehicleId;
            }
            List<int> fitted = _build?.Upgrades.Select(p => p.Id).ToList() ?? new List<int>();

            _catalog = _parts.GetAll().ToList();
            _customerList = _customers.GetAll().ToList();

            _loading = true;
            _customer.Properties.Items.Clear();
            _customer.Properties.Items.Add(NoCustomer);
            _customer.Properties.Items.AddRange(_customerList.Select(c => c.FullName).ToArray());
            _customer.SelectedIndex = _customerList.FindIndex(c => c.Id == customerId) + 1;
            _carChoices = ReadCars();
            _car.Properties.Items.Clear();
            _car.Properties.Items.AddRange(_carChoices.Select(c => c.Label).ToArray());
            int same = _carChoices.FindIndex(c => c.Car?.Id == carId && c.VehicleId == vehicleId);
            _car.SelectedIndex = same >= 0 ? same : _carChoices.Count > 0 ? 0 : -1;
            _loading = false;

            _advisor.Forget();
            Vehicle? vehicle = same >= 0 ? _models.GetById(_carChoices[same].VehicleId) : null;
            if (vehicle == null)
            {
                OpenCar();
                return;
            }

            // Parts that left the catalog are dropped; the rest come back with today's prices.
            var toolbox = new AdvisorToolbox(vehicle, _catalog, _rate.Value);
            _build = toolbox.TryBuild(fitted.Where(id => _catalog.Any(p => p.Id == id)), out _) ?? new Build(vehicle);
            _stock = BuildSummary.From(new Build(vehicle));
            _stockCurve = CurveOf(new Build(vehicle));
            Redraw(false);
        });
    }

    // The cars that can be chosen for the selected customer, or the whole catalog without one.
    private List<(string Label, int VehicleId, CustomerVehicle? Car)> ReadCars()
    {
        int index = _customer.SelectedIndex;
        if (index <= 0)
            return _models.GetAll().Select(v => ($"{v.Model} ({v.Year})", v.Id, (CustomerVehicle?)null)).ToList();

        return _cars.GetByCustomer(_customerList[index - 1].Id)
            .Select(c => ($"{c.Plate} - {c.Vehicle?.Model}", c.VehicleId, (CustomerVehicle?)c))
            .ToList();
    }

    // The second drop-down: the customer's cars, or every catalog model when there is no customer.
    private void FillCars()
    {
        if (_loading)
            return;

        Ui.Run(() =>
        {
            _carChoices = ReadCars();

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
        _advisor.Reset();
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

    // The build the advisor suggested replaces the current one.
    private void ApplyAdvisedBuild(Build advised)
    {
        _build = advised;
        Redraw(false);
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

    // Writes the build down as a quote for the customer's car and offers it as a PDF.
    private void SaveQuote()
    {
        CustomerVehicle? car = _car.SelectedIndex >= 0 ? _carChoices[_car.SelectedIndex].Car : null;
        if (_build == null || car == null)
        {
            Ui.Info("Teklif için önce bir müşteri ve onun aracını seçin.");
            return;
        }
        if (_build.Upgrades.Count == 0)
        {
            Ui.Info("Teklif için en az bir modifiye parça takın.");
            return;
        }

        // A build that cannot work properly may still be wanted, but the shop should say so first.
        IReadOnlyList<string> problems = _build.GetProblems();
        if (problems.Count > 0
            && !Ui.Confirm("Bu kombinasyonda uyarılar var:\n\n• " + string.Join("\n• ", problems.Select(Translations.Of)) + "\n\nYine de teklif kaydedilsin mi?"))
            return;

        WorkOrder order = WorkOrder.From(car, _build, _rate.Value);
        WorkOrder? saved = null;
        if (!Ui.Run(() =>
            {
                _orders.Add(order);
                saved = _orders.GetById(order.Id);
            }) || saved == null)
            return;

        if (Ui.Confirm($"Teklif {saved.Id:0000} kaydedildi ({saved.GrandTotal.ToString("C2", Turkish)}).\nPDF olarak kaydedilsin mi?"))
            WorkOrderReport.SaveWithDialog(this, saved);
    }

    // ---------------------------------------------------------------- fitting parts

    private void Fit(Part part)
    {
        if (_build == null)
        {
            Ui.Info("Önce bir araç seçin.");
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
        Part? upgrade = _build?.Upgrades.FirstOrDefault(u => u.Category == _slot);
        if (_build == null || upgrade == null)
        {
            Ui.Info("Bu türde takılı bir modifiye parça yok.");
            return;
        }

        if (Ui.Run(() => _build.RemovePart(upgrade)))
            Redraw(false);
    }

    // ---------------------------------------------------------------- showing the result

    // Redraws everything from the build. firstSlot=true starts again from the first kind of part.
    private void Redraw(bool firstSlot)
    {
        _syncing = true;
        _slots.Enabled = _build != null;
        if (_build == null)
            _slots.SelectedIndex = -1;
        else if (firstSlot || _slots.SelectedIndex < 0)
            _slots.SelectedIndex = 0;
        _slot = _slots.SelectedIndex >= 0 ? (PartCategory)_slots.SelectedItem : null;
        _syncing = false;

        _animate = !firstSlot;
        _slots.Invalidate();
        ShowCandidates();
        ShowStats();
        ShowDyno();
        ShowCost();
        ShowProblems();
        ShowGarage();
        if (!firstSlot)
            ShowGarageForCosmetic();
        _animate = true;
    }

    // The car on its stage. A cosmetic slot switches to this tab, so the paint or wheel just chosen is seen.
    private void ShowGarage()
    {
        _garage.Show(_build);
        _garageTitle.Text = _build == null
            ? ""
            : $"{_build.Vehicle.Model}  ·  {BuildSummary.From(_build).Rating.Class} sınıfı";
    }

    private void ShowGarageForCosmetic()
    {
        if (_slot is PartCategory.Paint or PartCategory.Wheel or PartCategory.Tire or PartCategory.Spoiler
            or PartCategory.BodyKit or PartCategory.Suspension)
            _tabs.SelectedTabPageIndex = 0;
    }

    // The middle column: the title of the slot, what is in it, and one card for every part that fits.
    private void ShowCandidates(bool slide = false)
    {
        // When another slot is chosen the cards slide in from the right; a refill after fitting a part does not.
        TransitionManager? transition = null;
        if (slide && _cards.IsHandleCreated && _cards.Visible)
        {
            transition = new TransitionManager();
            transition.Transitions.Add(new Transition { Control = _cards, TransitionType = new SlideFadeTransition { Parameters = { EffectOptions = PushEffectOptions.FromRight } } });
            transition.StartTransition(_cards);
        }

        try
        {
            FillCandidates();
        }
        finally
        {
            transition?.EndTransition();
        }
    }

    private void FillCandidates()
    {
        _cards.SuspendLayout();
        foreach (Control old in _cards.Controls.Cast<Control>().ToList())
        {
            _cards.Controls.Remove(old);
            old.Dispose();
        }

        if (_slot == null || _build == null)
        {
            _slotTitle.Text = "";
            _slotInfo.Text = _build == null ? "Üstten bir araç seçin." : "";
            _revert.Visible = false;
            _cards.ResumeLayout();
            return;
        }

        PartCategory slot = _slot.Value;
        Part? installed = _build.GetInstalledPart(slot);
        Part? upgrade = _build.Upgrades.FirstOrDefault(u => u.Category == slot);

        _slotTitle.Text = Names.Of(slot);
        _slotInfo.Text = installed == null
            ? "Bu araçta bu parça yok."
            : $"Takılı: {installed.Name} ({(upgrade != null ? "modifiye" : "fabrika")})";
        _revert.Visible = upgrade != null;

        List<Part> parts = _catalog.Where(p => p.Category == slot).OrderBy(p => p.Price).ToList();
        if (parts.Count == 0)
        {
            _cards.Controls.Add(new LabelControl { Text = "Katalogda bu türde parça yok.", Location = new Point(0, 8), ForeColor = Muted });
        }

        // Dock.Top stacks the last control added on top, so the cheapest part is added last.
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            Part part = parts[i];
            bool isInstalled = installed != null && installed.Id == part.Id;
            _cards.Controls.Add(new PartCard(part, isInstalled, upgrade != null && isInstalled, Fit));
        }
        _cards.ResumeLayout();
    }

    private void ShowStats()
    {
        var rows = new List<StatRow>();
        if (_build != null && _stock != null)
        {
            BuildSummary now = BuildSummary.From(_build);
            rows.Add(StatRow.Of(_stock.Horsepower, now.Horsepower, StatFormats[0], higherIsBetter: true));
            rows.Add(StatRow.Of(_stock.Torque, now.Torque, StatFormats[1], true));
            rows.Add(StatRow.Of(_stock.WeightKg, now.WeightKg, StatFormats[2], false));
            rows.Add(StatRow.Of(_stock.ZeroToHundredSeconds, now.ZeroToHundredSeconds, StatFormats[3], false));
            rows.Add(StatRow.Of(_stock.TopSpeedKmh, now.TopSpeedKmh, StatFormats[4], true));
            rows.Add(StatRow.Of(_stock.BrakingMeters, now.BrakingMeters, StatFormats[5], false));
            rows.Add(StatRow.Of(_stock.Grip, now.Grip, StatFormats[6], true));

            _class.Text = now.Rating.Class.ToString();
            _class.Appearance.ForeColor = Theme.ClassColor(now.Rating.Class);
            _index.Text = $"Performans indeksi {now.Rating.Index}";
        }
        else
        {
            _class.Text = "";
            _index.Text = "Bir araç seçin";
        }

        for (int r = 0; r < _statCells.Count; r++)
        {
            LabelControl[] cells = _statCells[r];
            StatRow? row = r < rows.Count ? rows[r] : null;
            cells[1].Text = row?.Stock ?? "";
            if (row?.NowValue is double value)
            {
                if (_animate)
                    _nowTween[r].To(value);
                else
                    _nowTween[r].Set(value);
            }
            else
            {
                _nowTween[r].Clear(row?.Now ?? "");
            }
            cells[3].Text = row?.Change ?? "";
            cells[3].Appearance.ForeColor = row?.Better is bool better ? (better ? Good : Bad) : Muted;
        }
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
            foreach (NumberTween tween in _costTween.Values)
                tween.Clear("-");
            return;
        }

        decimal rate = _rate.Value;
        _costName["labor"].Text = $"İşçilik ({_build.GetTotalLaborHours():0.#} saat)";
        Count("parts", _build.GetTotalPrice());
        Count("labor", _build.GetTotalLaborCost(rate));
        Count("total", _build.GetGrandTotal(rate));
    }

    // Money runs up or down to its new value; a new car shows its figures at once.
    private void Count(string key, decimal value)
    {
        if (_animate)
            _costTween[key].To((double)value);
        else
            _costTween[key].Set((double)value);
    }

    private void ShowProblems()
    {
        if (_build == null)
        {
            _problems.Text = "";
            return;
        }

        IReadOnlyList<string> problems = _build.GetProblems();
        _problems.Appearance.ForeColor = problems.Count == 0 ? Good : Bad;
        _problems.Text = problems.Count == 0
            ? "Bu kombinasyonda sorun yok."
            : string.Join(Environment.NewLine, problems.Select(p => "• " + Translations.Of(p)));
    }

    // ---------------------------------------------------------------- a part as a card

    // One part: name, price, what it does, and the button that fits it.
    private sealed class PartCard : PanelControl
    {
        public PartCard(Part part, bool installed, bool isUpgrade, Action<Part> fit)
        {
            BorderStyle = BorderStyles.NoBorder;
            Appearance.BackColor = Color.FromArgb(44, 44, 44);
            Appearance.Options.UseBackColor = true;
            Dock = DockStyle.Top;
            Height = 100;
            Margin = new Padding(0, 0, 0, 8);
            Padding = new Padding(0, 0, 0, 0);

            const int width = 420;
            Size = new Size(width, 100);

            var strip = new PanelControl { Dock = DockStyle.Left, Width = 5, BorderStyle = BorderStyles.NoBorder };
            strip.Appearance.BackColor = installed ? (isUpgrade ? Theme.Accent : Good) : Color.FromArgb(64, 64, 64);
            strip.Appearance.Options.UseBackColor = true;

            var name = new LabelControl
            {
                Text = part.Name,
                Location = new Point(18, 8),
                Size = new Size(width - 160, 24),
                AutoSizeMode = LabelAutoSizeMode.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            name.Appearance.Font = new Font("Segoe UI Semibold", 11.5F);
            name.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

            var price = new LabelControl
            {
                Text = part.Price.ToString("C0", Turkish),
                Location = new Point(width - 132, 8),
                Size = new Size(120, 24),
                AutoSizeMode = LabelAutoSizeMode.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            price.Appearance.Font = new Font("Segoe UI Semibold", 11.5F);
            price.Appearance.ForeColor = Theme.Accent;
            price.Appearance.TextOptions.HAlignment = HorzAlignment.Far;

            var effect = new LabelControl
            {
                Text = Describe(part),
                Location = new Point(18, 34),
                Size = new Size(width - 160, 36),
                AutoSizeMode = LabelAutoSizeMode.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            effect.Appearance.ForeColor = Color.FromArgb(205, 205, 205);
            effect.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            effect.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

            var meta = new LabelControl
            {
                Text = $"İşçilik {part.LaborHours:0.#} saat  ·  {part.Weight:0.#} kg",
                Location = new Point(18, 74),
                Size = new Size(width - 160, 20),
                AutoSizeMode = LabelAutoSizeMode.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            meta.Appearance.ForeColor = Muted;
            meta.Appearance.Font = new Font("Segoe UI", 8.5F);

            var button = new SimpleButton
            {
                Text = installed ? "Takılı" : "Tak",
                Enabled = !installed,
                Size = new Size(104, 34),
                Location = new Point(width - 116, 52),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            if (!installed)
                button.Appearance.Font = new Font("Segoe UI Semibold", 10F);
            button.Click += (_, _) => fit(part);

            Controls.AddRange(new Control[] { name, price, effect, meta, button, strip });

            // The card lights up a little while the pointer is over it.
            var hover = new HoverFade(this, Color.FromArgb(44, 44, 44), Color.FromArgb(62, 58, 52), c =>
            {
                Appearance.BackColor = c;
                Invalidate();
            });
            hover.Watch(new Control[] { this, name, price, effect, meta, button });

            if (!installed)
            {
                foreach (Control control in new Control[] { this, name, price, effect, meta })
                    control.DoubleClick += (_, _) => fit(part);
            }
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

    // ---------------------------------------------------------------- a row of the comparison

    private sealed class StatRow
    {
        public string Stock { get; }
        public string Now { get; }
        public string Change { get; }

        // The number behind Now, so the screen can run it up from the old value; null when there is none.
        public double? NowValue { get; }

        // True when the change is for the better; null when nothing changed.
        public bool? Better { get; }

        private StatRow(string stock, string now, double? nowValue, string change, bool? better)
        {
            Stock = stock;
            Now = now;
            NowValue = nowValue;
            Change = change;
            Better = better;
        }

        public static StatRow Of(double? stock, double? now, string format, bool higherIsBetter)
        {
            if (stock == null || now == null)
                return new StatRow(stock?.ToString(format) ?? "-", now?.ToString(format) ?? "-", null, "", null);

            double diff = now.Value - stock.Value;
            // "Changed" means the two numbers look different as shown, so no "+0.0" noise.
            bool changed = stock.Value.ToString(format) != now.Value.ToString(format);
            string change = !changed ? "" : (diff > 0 ? "+" : "") + diff.ToString(format);
            bool? better = !changed ? null : (diff > 0) == higherIsBetter;
            return new StatRow(stock.Value.ToString(format), now.Value.ToString(format), now.Value, change, better);
        }
    }
}
