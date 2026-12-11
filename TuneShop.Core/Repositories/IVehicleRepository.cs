using TuneShop.Core.Models;

namespace TuneShop.Core.Repositories
{
    // The vehicle catalog: car models with their factory figures.
    public interface IVehicleRepository
    {
        IReadOnlyList<Vehicle> GetAll();
        Vehicle? GetById(int id);
        void Add(Vehicle vehicle);
        void Update(Vehicle vehicle);
        void Delete(int id);
    }
}
