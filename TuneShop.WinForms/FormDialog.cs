using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;

namespace TuneShop.WinForms;

// The frame every edit dialog shares: a column of labelled fields, a red area for what is wrong
// and Save / Cancel. A dialog only says which fields it has and how to apply them.
public abstract class FormDialog : XtraForm
{
    private const int RowHeight = 46;
    private const int ProblemsHeight = 64;
    private const int ButtonsHeight = 60;

    private readonly TableLayoutPanel _rows = new TableLayoutPanel
    {
        Dock = DockStyle.Fill,
        ColumnCount = 2,
        AutoScroll = true,
        Padding = new Padding(16, 12, 16, 0)
    };
    private readonly LabelControl _problems = new LabelControl();
    private readonly DXErrorProvider _errors = new DXErrorProvider();
    private readonly int _width;
    private int _rowCount;

    protected FormDialog(string title, int width = 480)
    {
        _width = width;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _problems.Dock = DockStyle.Bottom;
        _problems.Height = ProblemsHeight;
        _problems.Padding = new Padding(16, 0, 16, 0);
        _problems.AutoSizeMode = LabelAutoSizeMode.None;
        _problems.Appearance.ForeColor = Color.FromArgb(255, 99, 99);
        _problems.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _problems.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        var buttons = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = ButtonsHeight,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };
        var save = new SimpleButton { Text = "Kaydet", Size = new Size(110, 34) };
        var cancel = new SimpleButton { Text = "İptal", Size = new Size(110, 34) };
        save.Location = new Point(width - 260, 12);
        cancel.Location = new Point(width - 140, 12);
        save.Click += (_, _) => TrySave();
        cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;

        // The control added last is laid out first: buttons at the very bottom, then the red text,
        // and the fields take the rest.
        Controls.Add(_rows);
        Controls.Add(_problems);
        Controls.Add(buttons);
    }

    // Checks the fields and applies them. Report each wrong field with Problem(...) and return false.
    protected abstract bool Apply();

    protected void AddRow(string caption, Control editor)
    {
        _rows.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _rows.Controls.Add(new LabelControl { Text = caption, Anchor = AnchorStyles.Left }, 0, _rowCount);
        editor.Dock = DockStyle.None;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _rows.Controls.Add(editor, 1, _rowCount);
        _rowCount++;
    }

    // Marks the field and adds the reason to the red text. Returns false so checks can be chained.
    protected bool Problem(Control field, string message)
    {
        _errors.SetError(field, message, ErrorType.Critical);
        _problems.Text += (_problems.Text.Length > 0 ? "\n" : "") + message;
        return false;
    }

    // The message of an exception without the ".NET (Parameter 'value')" tail.
    protected static string Plain(Exception e)
    {
        Exception inner = e is System.Reflection.TargetInvocationException { InnerException: not null } t ? t.InnerException! : e;
        int tail = inner.Message.IndexOf(" (Parameter", StringComparison.Ordinal);
        return tail > 0 ? inner.Message[..tail] : inner.Message;
    }

    protected static SpinEdit Number(decimal value, decimal min, decimal max, int decimals = 0)
    {
        var spin = new SpinEdit();
        spin.Properties.MinValue = min;
        spin.Properties.MaxValue = max;
        spin.Properties.IsFloatValue = decimals > 0;
        spin.Properties.EditMask = decimals > 0 ? "n" + decimals : "n0";
        spin.Properties.Increment = decimals > 0 ? 0.1m : 1;
        spin.Value = Math.Min(Math.Max(value, min), max);
        return spin;
    }

    // The same for an enum type that is only known while running. Items keep the order of the values.
    protected static ComboBoxEdit Choice(Type enumType, object selected, Func<Enum, string> label)
    {
        var combo = new ComboBoxEdit();
        combo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        Array values = Enum.GetValues(enumType);
        combo.Properties.Items.AddRange(values.Cast<Enum>().Select(label).ToArray());
        combo.SelectedIndex = Array.IndexOf(values, selected);
        return combo;
    }

    // A choice among the values of an enum, shown with the words the person at the counter uses.
    protected static ComboBoxEdit Choice<TEnum>(TEnum selected, Func<TEnum, string> label) where TEnum : struct, Enum
    {
        var combo = new ComboBoxEdit();
        combo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        TEnum[] values = Enum.GetValues<TEnum>();
        combo.Properties.Items.AddRange(values.Select(label).ToArray());
        combo.SelectedIndex = Array.IndexOf(values, selected);
        return combo;
    }

    // The value picked in a combo made with Choice<TEnum>.
    protected static TEnum Picked<TEnum>(ComboBoxEdit combo) where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>()[combo.SelectedIndex];

    private void TrySave()
    {
        _errors.ClearErrors();
        _problems.Text = "";
        if (Apply())
            DialogResult = DialogResult.OK;
    }

    protected override void OnLoad(EventArgs e)
    {
        // Tall enough for the fields that were added, but never taller than a small screen.
        int height = _rowCount * RowHeight + 12 + ProblemsHeight + ButtonsHeight;
        ClientSize = new Size(_width, Math.Min(height, 720));
        base.OnLoad(e);
    }
}
