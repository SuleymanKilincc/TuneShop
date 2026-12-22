using DevExpress.XtraEditors;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.WinForms.Views;

// Books a customer's car into the shop, or moves an existing booking.
public sealed class AppointmentEditForm : FormDialog
{
    private const int FirstHour = 8;
    private const int LastHour = 20;

    private readonly IAppointmentRepository _appointments;
    private readonly int _id;
    private readonly List<(int Id, string Label)> _cars;

    private readonly ComboBoxEdit _car = new ComboBoxEdit();
    private readonly DateEdit _day = new DateEdit();
    private readonly ComboBoxEdit _from = new ComboBoxEdit();
    private readonly ComboBoxEdit _to = new ComboBoxEdit();
    private readonly TextEdit _note = new TextEdit();

    // The half hours between opening and closing, offered for both ends of a booking.
    private static readonly TimeSpan[] Times = Enumerable.Range(0, (LastHour - FirstHour) * 2 + 1)
        .Select(i => TimeSpan.FromHours(FirstHour) + TimeSpan.FromMinutes(30 * i))
        .ToArray();

    // start and end are local times; existing is null for a new booking.
    public AppointmentEditForm(IAppointmentRepository appointments, List<(int Id, string Label)> cars,
        Appointment? existing, DateTime start, DateTime end)
        : base(existing == null ? "Yeni randevu" : "Randevuyu düzenle", 520)
    {
        _appointments = appointments;
        _cars = cars;
        _id = existing?.Id ?? 0;

        _car.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _car.Properties.Items.AddRange(cars.Select(c => c.Label).ToArray());
        _car.SelectedIndex = existing == null ? 0 : cars.FindIndex(c => c.Id == existing.CustomerVehicleId);

        _day.DateTime = start.Date;
        _day.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _day.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _day.Properties.EditMask = "dd.MM.yyyy";

        foreach (ComboBoxEdit time in new[] { _from, _to })
        {
            time.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            time.Properties.Items.AddRange(Times.Select(t => t.ToString(@"hh\:mm")).ToArray());
        }
        _from.SelectedIndex = Nearest(start.TimeOfDay);
        _to.SelectedIndex = Nearest(end.TimeOfDay);

        _note.Text = existing?.Note ?? "";
        _note.Properties.MaxLength = 200;

        AddRow("Araç *", _car);
        AddRow("Gün *", _day);
        AddRow("Başlangıç *", _from);
        AddRow("Bitiş *", _to);
        AddRow("Not", _note);
    }

    private static int Nearest(TimeSpan time) =>
        Math.Clamp((int)Math.Round((time.TotalHours - FirstHour) * 2), 0, Times.Length - 1);

    protected override bool Apply()
    {
        if (_car.SelectedIndex < 0)
            return Problem(_car, "Bir araç seçin.");

        var appointment = new Appointment
        {
            Id = _id,
            CustomerVehicleId = _cars[_car.SelectedIndex].Id,
            Start = (_day.DateTime.Date + Times[_from.SelectedIndex]).ToUniversalTime(),
            End = (_day.DateTime.Date + Times[_to.SelectedIndex]).ToUniversalTime(),
            Note = _note.Text
        };

        try
        {
            if (_id == 0)
                _appointments.Add(appointment);
            else
                _appointments.Update(appointment);
            return true;
        }
        catch (Exception e)
        {
            return Problem(_to, Ui.Describe(e));
        }
    }
}
