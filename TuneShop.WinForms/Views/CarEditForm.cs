using DevExpress.XtraEditors;
using TuneShop.Core.Models;

namespace TuneShop.WinForms.Views;

// Registers a customer's car: which catalog model it is and its number plate.
public sealed class CarEditForm : FormDialog
{
    private readonly int _customerId;
    private readonly IReadOnlyList<Vehicle> _models;
    private readonly ComboBoxEdit _model = new ComboBoxEdit();
    private readonly TextEdit _plate = new TextEdit();

    // Filled when the person pressed Save.
    public CustomerVehicle? Saved { get; private set; }

    public CarEditForm(int customerId, IReadOnlyList<Vehicle> models) : base("Müşteriye araç ekle", 460)
    {
        _customerId = customerId;
        _models = models;

        _model.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _model.Properties.Items.AddRange(models.Select(v => $"{v.Model} ({v.Year})").ToArray());
        if (models.Count > 0)
            _model.SelectedIndex = 0;

        _plate.Properties.MaxLength = 12;
        _plate.Properties.NullValuePrompt = "Örnek: 34 ABC 123";

        AddRow("Araç modeli", _model);
        AddRow("Plaka *", _plate);
    }

    protected override bool Apply()
    {
        if (_models.Count == 0)
            return Problem(_model, "Katalogda araç modeli yok. Önce Araç Kataloğu'ndan ekleyin.");

        try
        {
            // The plate rules (length, capitals, no spaces) live in CustomerVehicle itself.
            Saved = new CustomerVehicle
            {
                CustomerId = _customerId,
                VehicleId = _models[_model.SelectedIndex].Id,
                Plate = _plate.Text
            };
            return true;
        }
        catch (ArgumentException)
        {
            return Problem(_plate, "Plaka 5 ile 10 harf veya rakam içermeli.");
        }
    }
}
