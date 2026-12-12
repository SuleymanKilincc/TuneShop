using DevExpress.XtraEditors;

namespace TuneShop.WinForms.Views;

// Small animations used by the screens. They only change how a value or a colour arrives on screen;
// the value itself always comes from the calculation, so the animation never decides a figure.

// A label whose number runs from the old value to the new one instead of jumping.
public sealed class NumberTween
{
    private const double Seconds = 0.45;

    private readonly LabelControl _label;
    private readonly Func<double, string> _format;
    private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 16 };

    private double _from;
    private double _to;
    private double _current;
    private DateTime _started;
    private bool _hasValue;

    public NumberTween(LabelControl label, Func<double, string> format)
    {
        _label = label;
        _format = format;
        _timer.Tick += (_, _) => Tick();
        label.Disposed += (_, _) => _timer.Dispose();
    }

    // Shows the value at once, without animation (a new car, an empty screen).
    public void Set(double value)
    {
        _timer.Stop();
        _current = _from = _to = value;
        _hasValue = true;
        _label.Text = _format(value);
    }

    // Runs from what is shown now to the new value.
    public void To(double value)
    {
        if (!_hasValue || !_label.IsHandleCreated || _label.Visible == false)
        {
            Set(value);
            return;
        }

        if (Math.Abs(value - _to) < 1e-9)
            return;

        _from = _current;
        _to = value;
        _started = DateTime.Now;
        _timer.Start();
    }

    // Clears the label (no car chosen).
    public void Clear(string text)
    {
        _timer.Stop();
        _hasValue = false;
        _label.Text = text;
    }

    private void Tick()
    {
        double t = Math.Min(1, (DateTime.Now - _started).TotalSeconds / Seconds);
        double eased = 1 - Math.Pow(1 - t, 3);
        _current = _from + (_to - _from) * eased;
        _label.Text = _format(t >= 1 ? _to : _current);
        if (t >= 1)
        {
            _current = _to;
            _timer.Stop();
        }
    }
}

// Fades a panel's colour towards another one while the mouse is over it.
public sealed class HoverFade
{
    private readonly Control _owner;
    private readonly Color _normal;
    private readonly Color _hover;
    private readonly Action<Color> _apply;
    private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 16 };
    private double _t;

    public HoverFade(Control owner, Color normal, Color hover, Action<Color> apply)
    {
        _owner = owner;
        _normal = normal;
        _hover = hover;
        _apply = apply;
        _timer.Tick += (_, _) => Tick();
        owner.Disposed += (_, _) => _timer.Dispose();
    }

    // Hook every control of the card: the pointer is "over" the card as long as it is inside its bounds,
    // even when it moves from the card onto one of its labels.
    public void Watch(IEnumerable<Control> controls)
    {
        foreach (Control control in controls)
        {
            control.MouseEnter += (_, _) => _timer.Start();
            control.MouseLeave += (_, _) => _timer.Start();
        }
    }

    private void Tick()
    {
        bool inside = _owner.IsHandleCreated && _owner.ClientRectangle.Contains(_owner.PointToClient(Cursor.Position));
        _t = Math.Clamp(_t + (inside ? 0.12 : -0.12), 0, 1);
        _apply(Color.FromArgb(
            (int)(_normal.R + (_hover.R - _normal.R) * _t),
            (int)(_normal.G + (_hover.G - _normal.G) * _t),
            (int)(_normal.B + (_hover.B - _normal.B) * _t)));
        if ((inside && _t >= 1) || (!inside && _t <= 0))
            _timer.Stop();
    }
}
