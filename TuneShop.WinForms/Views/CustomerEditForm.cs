using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using TuneShop.Core.Models;

namespace TuneShop.WinForms.Views;

// A small dialog to add a customer or change one. The rules are the same as in the Customer class;
// they are checked here too so the message appears under the field that is wrong.
public sealed class CustomerEditForm : XtraForm
{
    private readonly TextEdit _name = new TextEdit();
    private readonly TextEdit _phone = new TextEdit();
    private readonly TextEdit _email = new TextEdit();
    private readonly DXErrorProvider _errors = new DXErrorProvider();
    private readonly LabelControl _problems = new LabelControl();

    private readonly Customer? _existing;
    private readonly Func<string, bool> _phoneTaken;

    // Filled when the person pressed Save.
    public Customer? Saved { get; private set; }

    // phoneTaken answers: does another customer already have this number?
    public CustomerEditForm(Customer? existing, Func<string, bool> phoneTaken)
    {
        _existing = existing;
        _phoneTaken = phoneTaken;

        Text = existing == null ? "Yeni müşteri" : "Müşteriyi düzenle";
        ClientSize = new Size(440, 290);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        _name.Text = existing?.FullName ?? "";
        _phone.Text = existing?.Phone ?? "";
        _email.Text = existing?.Email ?? "";
        _name.Properties.MaxLength = 100;
        _phone.Properties.MaxLength = 20;
        _email.Properties.MaxLength = 100;
        _name.Properties.NullValuePrompt = "Örnek: Ada Yılmaz";
        _phone.Properties.NullValuePrompt = "Örnek: 0555 123 45 67";
        _email.Properties.NullValuePrompt = "İsteğe bağlı";

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 170,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(16, 16, 16, 0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, "Ad soyad *", _name);
        AddRow(layout, 1, "Telefon *", _phone);
        AddRow(layout, 2, "E-posta", _email);

        // The reasons a save was refused, written out so they can be read without hovering.
        _problems.AutoSizeMode = LabelAutoSizeMode.None;
        _problems.Location = new Point(16, 178);
        _problems.Size = new Size(408, 50);
        _problems.Appearance.ForeColor = Color.FromArgb(255, 99, 99);
        _problems.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var save = new SimpleButton { Text = "Kaydet", Size = new Size(110, 34), Location = new Point(200, 240) };
        var cancel = new SimpleButton { Text = "İptal", Size = new Size(110, 34), Location = new Point(320, 240) };
        save.Click += (_, _) => Save();
        cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        AcceptButton = save;
        CancelButton = cancel;

        Controls.Add(layout);
        Controls.Add(_problems);
        Controls.Add(save);
        Controls.Add(cancel);
    }

    private static void AddRow(TableLayoutPanel layout, int row, string caption, TextEdit editor)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.Controls.Add(new LabelControl { Text = caption, Anchor = AnchorStyles.Left }, 0, row);
        editor.Dock = DockStyle.None;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        layout.Controls.Add(editor, 1, row);
    }

    private void Save()
    {
        _errors.ClearErrors();
        _problems.Text = "";

        string name = _name.Text.Trim();
        string digits = new string(_phone.Text.Where(char.IsDigit).ToArray());
        string email = _email.Text.Trim();

        bool ok = true;
        ok &= Check(_name, name.Length == 0 ? "Ad soyad boş olamaz." : null);
        ok &= Check(_phone,
            digits.Length < Customer.MinPhoneDigits ? $"Telefon numarası en az {Customer.MinPhoneDigits} rakam olmalı."
            : _phoneTaken(digits) ? "Bu telefon numarası başka bir müşteride kayıtlı."
            : null);
        ok &= Check(_email, email.Length > 0 && !email.Contains('@') ? "E-posta adresi '@' içermeli." : null);
        if (!ok)
            return;

        if (_existing != null)
        {
            _existing.FullName = name;
            _existing.Phone = digits;
            _existing.Email = email;
            Saved = _existing;
        }
        else
        {
            Saved = new Customer { FullName = name, Phone = digits, Email = email };
        }
        DialogResult = DialogResult.OK;
    }

    // Shows the message next to the field; returns true when there is nothing to complain about.
    private bool Check(Control field, string? problem)
    {
        if (problem == null)
            return true;

        _errors.SetError(field, problem, ErrorType.Critical);
        _problems.Text += (_problems.Text.Length > 0 ? "\n" : "") + problem;
        return false;
    }
}
