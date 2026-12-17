using DevExpress.XtraEditors;
using TuneShop.Core.Models;

namespace TuneShop.WinForms.Views;

// A small dialog to add a customer or change one. The rules are the same as in the Customer class;
// they are checked here too so the message appears under the field that is wrong.
public sealed class CustomerEditForm : FormDialog
{
    private readonly TextEdit _name = new TextEdit();
    private readonly TextEdit _phone = new TextEdit();
    private readonly TextEdit _email = new TextEdit();

    private readonly Customer? _existing;
    private readonly Func<string, bool> _phoneTaken;

    // Filled when the person pressed Save.
    public Customer? Saved { get; private set; }

    // phoneTaken answers: does another customer already have this number?
    public CustomerEditForm(Customer? existing, Func<string, bool> phoneTaken)
        : base(existing == null ? "Yeni müşteri" : "Müşteriyi düzenle", 460)
    {
        _existing = existing;
        _phoneTaken = phoneTaken;

        _name.Text = existing?.FullName ?? "";
        _phone.Text = existing?.Phone ?? "";
        _email.Text = existing?.Email ?? "";
        _name.Properties.MaxLength = 100;
        _phone.Properties.MaxLength = 20;
        _email.Properties.MaxLength = 100;
        _name.Properties.NullValuePrompt = "Örnek: Ada Yılmaz";
        _phone.Properties.NullValuePrompt = "Örnek: 0555 123 45 67";
        _email.Properties.NullValuePrompt = "İsteğe bağlı";
        _name.Properties.NullValuePromptShowForEmptyValue = true;
        _phone.Properties.NullValuePromptShowForEmptyValue = true;
        _email.Properties.NullValuePromptShowForEmptyValue = true;

        AddRow("Ad soyad *", _name);
        AddRow("Telefon *", _phone);
        AddRow("E-posta", _email);
    }

    protected override bool Apply()
    {
        string name = _name.Text.Trim();
        string digits = new string(_phone.Text.Where(char.IsDigit).ToArray());
        string email = _email.Text.Trim();

        bool ok = true;
        if (name.Length == 0)
            ok = Problem(_name, "Ad soyad boş olamaz.");
        if (digits.Length < Customer.MinPhoneDigits)
            ok = Problem(_phone, $"Telefon numarası en az {Customer.MinPhoneDigits} rakam olmalı.");
        else if (_phoneTaken(digits))
            ok = Problem(_phone, "Bu telefon numarası başka bir müşteride kayıtlı.");
        if (email.Length > 0 && !email.Contains('@'))
            ok = Problem(_email, "E-posta adresi '@' içermeli.");
        if (!ok)
            return false;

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
        return true;
    }
}
