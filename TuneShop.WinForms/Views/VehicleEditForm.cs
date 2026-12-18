using DevExpress.XtraEditors;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.WinForms.Views;

// Add a car model to the catalog or change one. The factory parts are not edited here.
public sealed class VehicleEditForm : FormDialog
{
    private readonly Vehicle? _existing;

    private readonly TextEdit _model = new TextEdit();
    private readonly SpinEdit _year;
    private readonly ComboBoxEdit _type;
    private readonly ComboBoxEdit _drivetrain;
    private readonly SpinEdit _horsepower;
    private readonly SpinEdit _torque;
    private readonly SpinEdit _weight;
    private readonly SpinEdit _drag;
    private readonly SpinEdit _area;

    // Filled when the person pressed Save.
    public Vehicle? Saved { get; private set; }

    public VehicleEditForm(Vehicle? existing) : base(existing == null ? "Yeni araç modeli" : "Araç modelini düzenle")
    {
        _existing = existing;

        _model.Text = existing?.Model ?? "";
        _model.Properties.MaxLength = 100;
        _model.Properties.NullValuePrompt = "Örnek: Aster Volta GT";
        _year = Number(existing?.Year ?? DateTime.Now.Year, 1900, 2100);
        _type = Choice(existing?.Type ?? VehicleType.Street, Names.Of);
        _drivetrain = Choice(existing?.Drivetrain ?? Drivetrain.Rwd, Names.Of);
        _horsepower = Number(existing?.Horsepower ?? 100, 1, 3000);
        _torque = Number(existing?.Torque ?? 150, 1, 4000);
        _weight = Number((decimal)(existing?.Weight ?? 1200), 1, 10000, 0);
        _drag = Number((decimal)(existing?.DragCoefficient ?? 0.32), 0.01m, 1.5m, 2);
        _area = Number((decimal)(existing?.FrontalAreaM2 ?? 2.2), 0.5m, 10m, 2);

        AddRow("Model *", _model);
        AddRow("Yıl", _year);
        AddRow("Tür", _type);
        AddRow("Çekiş", _drivetrain);
        AddRow("Güç (hp)", _horsepower);
        AddRow("Tork (Nm)", _torque);
        AddRow("Ağırlık (kg)", _weight);
        AddRow("Sürtünme katsayısı (Cd)", _drag);
        AddRow("Ön alan (m²)", _area);
    }

    protected override bool Apply()
    {
        string model = _model.Text.Trim();
        bool ok = true;
        if (model.Length == 0)
            ok = Problem(_model, "Model adı boş olamaz.");
        if (_drag.Value is <= 0 or > 1.5m)
            ok = Problem(_drag, "Sürtünme katsayısı 0 ile 1,5 arasında olmalı.");
        if (_area.Value is <= 0 or > 10)
            ok = Problem(_area, "Ön alan 0 ile 10 m² arasında olmalı.");
        if (!ok)
            return false;

        var type = Picked<VehicleType>(_type);
        Vehicle vehicle = _existing ?? new Vehicle(model, 1, 1, 1, type, DateTime.Now.Year);

        vehicle.Model = model;
        vehicle.Year = (int)_year.Value;
        vehicle.Type = type;
        vehicle.Drivetrain = Picked<Drivetrain>(_drivetrain);
        vehicle.Horsepower = (int)_horsepower.Value;
        vehicle.Torque = (int)_torque.Value;
        vehicle.Weight = (double)_weight.Value;
        vehicle.DragCoefficient = (double)_drag.Value;
        vehicle.FrontalAreaM2 = (double)_area.Value;

        Saved = vehicle;
        return true;
    }
}
