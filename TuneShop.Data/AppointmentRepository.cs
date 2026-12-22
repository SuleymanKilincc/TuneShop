using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public AppointmentRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        public AppointmentRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        public IReadOnlyList<Appointment> GetAll()
        {
            using TuneShopDbContext db = _createContext();
            return db.Appointments
                .AsNoTracking()
                .Include(a => a.CustomerVehicle).ThenInclude(c => c!.Vehicle)
                .Include(a => a.CustomerVehicle).ThenInclude(c => c!.Customer)
                .OrderBy(a => a.Start)
                .ToList();
        }

        public void Add(Appointment appointment)
        {
            using TuneShopDbContext db = _createContext();
            Check(db, appointment);

            // The car already exists; only the appointment is new.
            appointment.CustomerVehicle = null;
            db.Appointments.Add(appointment);
            db.SaveChanges();
        }

        public void Update(Appointment appointment)
        {
            using TuneShopDbContext db = _createContext();
            Appointment saved = db.Appointments.Find(appointment.Id)
                ?? throw new InvalidOperationException("Appointment not found.");
            Check(db, appointment);

            saved.CustomerVehicleId = appointment.CustomerVehicleId;
            saved.Start = appointment.Start;
            saved.End = appointment.End;
            saved.Note = appointment.Note;
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            Appointment appointment = db.Appointments.Find(id)
                ?? throw new InvalidOperationException("Appointment not found.");

            db.Appointments.Remove(appointment);
            db.SaveChanges();
        }

        private static void Check(TuneShopDbContext db, Appointment appointment)
        {
            if (!db.CustomerVehicles.Any(c => c.Id == appointment.CustomerVehicleId))
                throw new InvalidOperationException("Car not found.");

            // Only the appointments that touch this time matter.
            appointment.EnsureFits(db.Appointments
                .AsNoTracking()
                .Where(a => a.Start < appointment.End && a.End > appointment.Start)
                .ToList());
        }
    }
}
