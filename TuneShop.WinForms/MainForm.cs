using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using TuneShop.WinForms.Views;

namespace TuneShop.WinForms;

// The shell: a title band on top, the menu on the left and the chosen screen in the middle.
public class MainForm : XtraForm
{
    private readonly AccordionControl _menu = new AccordionControl();
    private readonly PanelControl _content = new PanelControl();
    private readonly LabelControl _pageTitle = new LabelControl();

    // Screens are built the first time they are opened and then kept.
    private readonly Dictionary<string, Control> _views = new Dictionary<string, Control>();
    private readonly Dictionary<string, Func<Control>> _factories = new Dictionary<string, Func<Control>>();

    public MainForm()
    {
        Text = "TuneShop - Modifiye Atölyesi";
        Size = new Size(1280, 800);
        MinimumSize = new Size(1200, 700);
        WindowState = FormWindowState.Maximized;   // use the whole screen: the screens are laid out to fit without scrolling
        StartPosition = FormStartPosition.CenterScreen;

        // Docking order: the control added last is placed first. The title band goes first so it
        // spans the whole width, then the menu, and the middle area takes what is left.
        BuildContent();
        BuildMenu();
        BuildHeader();

        AddScreen("Müşteriler", IconKind.Customers, () => new CustomersView());
        AddScreen("Araç Kataloğu", IconKind.Vehicles, () => new VehiclesView());
        AddScreen("Parça Kataloğu", IconKind.Catalog, () => new PartsView());
        AddScreen("Modifiye Atölyesi", IconKind.Workshop, () => new TuningView());
        AddScreen("İş Emirleri", IconKind.Orders, () => new WorkOrdersView());
        AddScreen("Randevular", IconKind.Calendar, () => new CalendarView());
        AddScreen("Panel", IconKind.Dashboard, () => new DashboardView());

        Load += (_, _) => Open("Müşteriler");
    }

    private void BuildHeader()
    {
        var header = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 64,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };

        var logo = new LabelControl
        {
            Text = "TUNESHOP",
            Location = new Point(20, 10),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(260, 44)
        };
        logo.Appearance.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold);
        logo.Appearance.ForeColor = Theme.Accent;
        logo.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _pageTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _pageTitle.AutoSizeMode = LabelAutoSizeMode.None;
        _pageTitle.Size = new Size(420, 44);
        _pageTitle.Location = new Point(header.Width - 440, 10);
        _pageTitle.Appearance.Font = new Font("Segoe UI", 14F);
        _pageTitle.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _pageTitle.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        header.Controls.Add(logo);
        header.Controls.Add(_pageTitle);
        Controls.Add(header);
    }

    private void BuildMenu()
    {
        _menu.Dock = DockStyle.Left;
        _menu.Width = 230;
        _menu.AllowItemSelection = true;
        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Tag is string name)
                Open(name);
        };
        Controls.Add(_menu);
    }

    private void BuildContent()
    {
        _content.Dock = DockStyle.Fill;
        _content.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        Controls.Add(_content);
    }

    private void AddScreen(string name, IconKind icon, Func<Control> create)
    {
        _factories[name] = create;
        _menu.Elements.Add(new AccordionControlElement
        {
            Text = name,
            Tag = name,
            Style = ElementStyle.Item,
            ImageOptions = { Image = Icons.Render(icon, 20, Color.FromArgb(220, 220, 220)) }
        });
    }

    private void Open(string name)
    {
        if (!_views.TryGetValue(name, out Control? view))
        {
            view = _factories[name]();
            view.Dock = DockStyle.Fill;
            _views[name] = view;
        }

        // The old screen slides out and the new one fades in. The transition takes a picture of the area
        // before and after the swap, so the swap itself is done between Start and End.
        bool first = _content.Controls.Count == 0;
        var transition = new TransitionManager();
        if (!first)
        {
            transition.Transitions.Add(new Transition { Control = _content, TransitionType = new SlideFadeTransition { Parameters = { EffectOptions = PushEffectOptions.FromRight } } });
            transition.StartTransition(_content);
        }

        _content.Controls.Clear();
        _content.Controls.Add(view);
        _pageTitle.Text = name;

        if (!first)
            transition.EndTransition();

        AccordionControlElement? item = _menu.Elements.FirstOrDefault(e => e.Tag as string == name);
        if (item != null)
            _menu.SelectedElement = item;
    }
}
