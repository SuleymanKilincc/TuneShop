using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class VehicleRepository : IVehicleRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public VehicleRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        public VehicleRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        public IReadOnlyList<Vehicle> GetAll()
        {
            using TuneShopDbContext db = _createContext();
            return db.Vehicles.AsNoTracking().OrderBy(v => v.Model).ThenBy(v => v.Year).ToList();
        }

        public Vehicle? GetById(int id)
        {
            using TuneShopDbContext db = _createContext();
            return db.Vehicles.AsNoTracking().FirstOrDefault(v => v.Id == id);
        }

        public void Add(Vehicle vehicle)
        {
            using TuneShopDbContext db = _createContext();
            db.Vehicles.Add(vehicle);
            db.SaveChanges();
        }

        public void Update(Vehicle vehicle)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.Vehicles.Any(v => v.Id == vehicle.Id))
                throw new InvalidOperationException("Vehicle not found.");

            db.Vehicles.Update(vehicle);
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            Vehicle vehicle = db.Vehicles.Find(id)
                ?? throw new InvalidOperationException("Vehicle not found.");

            if (db.CustomerVehicles.Any(c => c.VehicleId == id))
                throw new InvalidOperationException("This model cannot be deleted: a customer owns one.");

            db.Vehicles.Remove(vehicle);
            db.SaveChanges();
        }
    }
}
