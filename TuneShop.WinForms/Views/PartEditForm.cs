using System.Reflection;
using DevExpress.XtraEditors;
using TuneShop.Core.Parts;

namespace TuneShop.WinForms.Views;

// One form for all fifteen kinds of part: the fields are the settable properties of the part's own
// class, so a new kind of part gets a form without writing one. The rules stay in the part classes;
// this form tries each value and shows the part's refusal next to the field.
public sealed class PartEditForm : FormDialog
{
    private readonly Part _part;
    private readonly List<(PropertyInfo Property, Control Editor)> _fields = new List<(PropertyInfo, Control)>();

    // Filled when the person pressed Save.
    public Part? Saved { get; private set; }

    public PartEditForm(Part part, bool isNew)
        : base($"{(isNew ? "Yeni" : "Düzenle")}: {Names.Of(part.Category)}", 520)
    {
        _part = part;

        foreach (PropertyInfo property in EditableProperties(part.GetType()))
        {
            Control editor = CreateEditor(property, part);
            string caption = Names.Caption(part.GetType(), property.Name);
            AddRow(property.Name == nameof(Part.Name) ? caption + " *" : caption, editor);
            _fields.Add((property, editor));
        }
    }

    // The shared fields (name, price, weight, labor) come first, then the ones of this kind of part.
    private static IEnumerable<PropertyInfo> EditableProperties(Type partType) => partType
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.Name != nameof(Part.Id) && p.SetMethod?.IsPublic == true)
        .OrderBy(p => p.DeclaringType == typeof(Part) ? 0 : 1)
        .ThenBy(p => p.MetadataToken);

    private static Control CreateEditor(PropertyInfo property, Part part)
    {
        object? value = property.GetValue(part);
        Type type = property.PropertyType;

        if (type == typeof(string))
        {
            var text = new TextEdit { Text = (string?)value ?? "" };
            text.Properties.MaxLength = 100;
            return text;
        }
        if (type.IsEnum)
            return Choice(type, value!, Names.Option);
        if (type == typeof(int))
            return Number((int)value!, 0, 1_000_000);
        if (type == typeof(double))
            return Number((decimal)(double)value!, 0, 100_000, 2);
        if (type == typeof(decimal))
            return Number((decimal)value!, 0, 100_000_000, 2);

        throw new NotSupportedException($"No editor for {type.Name}.");
    }

    // SpinEdit and ComboBoxEdit are kinds of TextEdit, so they have to be asked about first.
    private static object Read(Type type, Control editor) => editor switch
    {
        SpinEdit spin => type == typeof(int) ? (int)spin.Value : type == typeof(double) ? (double)spin.Value : spin.Value,
        ComboBoxEdit combo => Enum.GetValues(type).GetValue(combo.SelectedIndex)!,
        TextEdit text => text.Text.Trim(),
        _ => throw new NotSupportedException()
    };

    protected override bool Apply()
    {
        bool ok = true;
        foreach ((PropertyInfo property, Control editor) in _fields)
        {
            string caption = Names.Caption(_part.GetType(), property.Name);
            try
            {
                if (property.Name == nameof(Part.Name) && ((TextEdit)editor).Text.Trim().Length == 0)
                    throw new ArgumentException("Ad boş olamaz.");

                property.SetValue(_part, Read(property.PropertyType, editor));
            }
            catch (Exception e) when (e is TargetInvocationException or ArgumentException)
            {
                ok = Problem(editor, $"{caption}: {Translations.Of(Plain(e))}");
            }
        }

        Saved = ok ? _part : null;
        return ok;
    }
}
