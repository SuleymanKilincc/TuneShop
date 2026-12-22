using TuneShop.Core.Models;

namespace TuneShop.Core.Repositories
{
    public interface IAppointmentRepository
    {
        IReadOnlyList<Appointment> GetAll();

        // Both refuse a time that does not fit; see Appointment.EnsureFits.
        void Add(Appointment appointment);
        void Update(Appointment appointment);

        void Delete(int id);
    }
}
