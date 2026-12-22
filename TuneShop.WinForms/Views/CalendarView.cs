using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;
using TuneShop.Core.Repositories;
using TuneShop.Data;
using Booking = TuneShop.Core.Models.Appointment;

namespace TuneShop.WinForms.Views;

// The shop calendar: which car comes in when. The calendar only shows the bookings; adding and
// changing go through our own form and repository, so the lift rule cannot be walked around.
public class CalendarView : XtraUserControl
{
    private readonly IAppointmentRepository _appointments;
    private readonly ICustomerRepository _customers;
    private readonly ICustomerVehicleRepository _cars;

    private readonly SchedulerControl _scheduler = new SchedulerControl();
    private readonly SchedulerDataStorage _storage = new SchedulerDataStorage();
    private readonly LabelControl _count = new LabelControl();

    private List<Booking> _list = new List<Booking>();

    public CalendarView() : this(new AppointmentRepository(), new CustomerRepository(), new CustomerVehicleRepository())
    {
    }

    public CalendarView(IAppointmentRepository appointments, ICustomerRepository customers, ICustomerVehicleRepository cars)
    {
        _appointments = appointments;
        _customers = customers;
        _cars = cars;

        BuildCalendar();
        BuildToolbar();

        VisibleChanged += (_, _) =>
        {
            // The screen is kept after the first visit; cars and customers may have changed meanwhile.
            if (Visible)
                Reload();
        };
        Load += (_, _) => Reload();
    }

    private void BuildToolbar()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        SimpleButton add = Ui.Button("Yeni randevu", 16, 130);
        SimpleButton edit = Ui.Button("Düzenle", 156, 90);
        SimpleButton delete = Ui.Button("Sil", 256, 90);
        // The calendar has its own arrows above the days; these choose what it shows.
        SimpleButton today = Ui.Button("Bugün", 376, 80);
        SimpleButton day = Ui.Button("Gün", 466, 70);
        SimpleButton week = Ui.Button("Hafta", 542, 70);

        add.Click += (_, _) => AddBooking();
        edit.Click += (_, _) => EditSelected();
        delete.Click += (_, _) => DeleteSelected();
        today.Click += (_, _) => _scheduler.Start = DateTime.Today;
        day.Click += (_, _) => _scheduler.ActiveViewType = SchedulerViewType.Day;
        week.Click += (_, _) => _scheduler.ActiveViewType = SchedulerViewType.FullWeek;

        _count.Location = new Point(636, 19);
        _count.AutoSizeMode = LabelAutoSizeMode.None;
        _count.Size = new Size(260, 22);

        bar.Controls.AddRange(new Control[] { add, edit, delete, today, day, week, _count });
        Controls.Add(bar);
    }

    private void BuildCalendar()
    {
        _storage.Appointments.Mappings.AppointmentId = nameof(Row.Id);
        _storage.Appointments.Mappings.Start = nameof(Row.Start);
        _storage.Appointments.Mappings.End = nameof(Row.End);
        _storage.Appointments.Mappings.Subject = nameof(Row.Subject);
        _storage.Appointments.Mappings.Description = nameof(Row.Description);

        _scheduler.Dock = DockStyle.Fill;
        _scheduler.DataStorage = _storage;
        _scheduler.Views.FullWeekView.Enabled = true;
        _scheduler.ActiveViewType = SchedulerViewType.FullWeek;
        _scheduler.OptionsView.FirstDayOfWeek = FirstDayOfWeek.Monday;
        _scheduler.Start = DateTime.Today;

        // Only the opening hours are shown.
        var hours = new TimeOfDayInterval(TimeSpan.FromHours(8), TimeSpan.FromHours(20));
        foreach (DayView view in new[] { _scheduler.Views.DayView, _scheduler.Views.FullWeekView })
        {
            view.WorkTime = hours;
            view.ShowWorkTimeOnly = true;
            view.TimeScale = TimeSpan.FromHours(1);
            view.AllDayAreaScrollBarVisible = false;
            view.ShowAllDayArea = false;
        }

        _scheduler.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
        _scheduler.OptionsCustomization.AllowAppointmentCopy = UsedAppointmentType.None;
        _scheduler.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
        _scheduler.OptionsCustomization.AllowInplaceEditor = UsedAppointmentType.None;
        _scheduler.OptionsCustomization.AllowAppointmentMultiSelect = false;

        // The built-in menus and dialog are in English and would skip the rules.
        _scheduler.PopupMenuShowing += (_, e) => e.Menu.Items.Clear();
        _scheduler.EditAppointmentFormShowing += (_, e) =>
        {
            e.Handled = true;
            if (e.Appointment.Id is int id)
                Edit(id);
            else
                AddBooking();
        };

        // Dragging a booking to another time or stretching it saves it, if the new time fits.
        _scheduler.AppointmentDrop += (_, e) =>
        {
            e.Allow = false;
            Reschedule(e.SourceAppointment.Id, e.EditedAppointment.Start, e.EditedAppointment.End);
        };
        _scheduler.AppointmentResized += (_, e) =>
        {
            e.Allow = false;
            Reschedule(e.SourceAppointment.Id, e.EditedAppointment.Start, e.EditedAppointment.End);
        };

        Controls.Add(_scheduler);
    }

    // ---------------------------------------------------------------- showing

    private void Reload()
    {
        Ui.Run(() =>
        {
            _list = _appointments.GetAll().ToList();
            _storage.Appointments.DataSource = _list.Select(a => new Row(a)).ToList();
            _scheduler.RefreshData();
            _count.Text = $"{_list.Count} randevu · {Booking.Lifts} lift";
        });
    }

    // ---------------------------------------------------------------- actions

    private void AddBooking()
    {
        // The times marked on the calendar are offered as the new booking's time.
        TimeInterval marked = _scheduler.SelectedInterval;
        bool usable = marked.Start >= DateTime.Today && marked.Start.Hour >= 8 && marked.Duration < TimeSpan.FromHours(12);
        DateTime start = usable ? marked.Start : DateTime.Today.AddDays(1).AddHours(9);
        DateTime end = usable && marked.Duration >= TimeSpan.FromMinutes(30) ? start + marked.Duration : start.AddHours(1);

        Open(null, start, end);
    }

    private void EditSelected()
    {
        if (_scheduler.SelectedAppointments.Count == 0 || _scheduler.SelectedAppointments[0].Id is not int id)
        {
            Ui.Info("Önce takvimden bir randevu seçin.");
            return;
        }
        Edit(id);
    }

    private void Edit(int id)
    {
        Booking? booking = _list.FirstOrDefault(a => a.Id == id);
        if (booking != null)
            Open(booking, booking.Start.ToLocalTime(), booking.End.ToLocalTime());
    }

    private void Open(Booking? existing, DateTime start, DateTime end)
    {
        List<(int Id, string Label)> cars = new List<(int, string)>();
        if (!Ui.Run(() => cars = _customers.GetAll()
                .SelectMany(owner => _cars.GetByCustomer(owner.Id)
                    .Select(c => (c.Id, $"{c.Plate} · {owner.FullName} · {c.Vehicle?.Model}")))
                .ToList()))
            return;

        if (cars.Count == 0)
        {
            Ui.Info("Randevu için önce Müşteriler ekranından bir müşteri aracı ekleyin.");
            return;
        }

        using var form = new AppointmentEditForm(_appointments, cars, existing, start, end);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            _scheduler.Start = start.Date;
            Reload();
        }
    }

    private void Reschedule(object? id, DateTime start, DateTime end)
    {
        Booking? booking = _list.FirstOrDefault(a => a.Id.Equals(id));
        if (booking == null)
            return;

        Ui.Run(() =>
        {
            _appointments.Update(new Booking
            {
                Id = booking.Id,
                CustomerVehicleId = booking.CustomerVehicleId,
                Start = start.ToUniversalTime(),
                End = end.ToUniversalTime(),
                Note = booking.Note
            });
        });

        // Read again either way, so the calendar always shows what is really saved. Waits until the
        // calendar has finished with the drag.
        BeginInvoke(Reload);
    }

    private void DeleteSelected()
    {
        if (_scheduler.SelectedAppointments.Count == 0 || _scheduler.SelectedAppointments[0].Id is not int id)
        {
            Ui.Info("Önce takvimden bir randevu seçin.");
            return;
        }

        if (!Ui.Confirm("Seçili randevu silinsin mi?\nBu işlem geri alınamaz."))
            return;

        if (Ui.Run(() => _appointments.Delete(id)))
            Reload();
    }

    // What the calendar control reads: local times and the text on the box.
    private sealed class Row
    {
        public int Id { get; }
        public DateTime Start { get; }
        public DateTime End { get; }
        public string Subject { get; }
        public string Description { get; }

        public Row(Booking booking)
        {
            Id = booking.Id;
            Start = booking.Start.ToLocalTime();
            End = booking.End.ToLocalTime();
            var car = booking.CustomerVehicle;
            Subject = $"{car?.Plate} · {car?.Customer?.FullName} · {car?.Vehicle?.Model}";
            Description = booking.Note;
        }
    }
}
