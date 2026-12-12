using DevExpress.XtraEditors;
using TuneShop.Core.Enums;

namespace TuneShop.WinForms.Views;

// Asks which kind of part is being added.
public sealed class CategoryPickerForm : FormDialog
{
    private readonly ComboBoxEdit _category = new ComboBoxEdit();
    private readonly PartCategory[] _all = Enum.GetValues<PartCategory>();

    public PartCategory Chosen { get; private set; }

    public CategoryPickerForm() : base("Yeni parça", 420)
    {
        _category.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _category.Properties.Items.AddRange(_all.Select(Names.Of).ToArray());
        _category.SelectedIndex = 0;
        AddRow("Parça türü", _category);
    }

    protected override bool Apply()
    {
        Chosen = _all[_category.SelectedIndex];
        return true;
    }
}
