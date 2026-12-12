using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    // A vehicle is saved together with its factory parts and read back with them.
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
            List<Vehicle> vehicles = db.Vehicles.AsNoTracking().OrderBy(v => v.Model).ThenBy(v => v.Year).ToList();
            AttachStockParts(db, vehicles);
            return vehicles;
        }

        public Vehicle? GetById(int id)
        {
            using TuneShopDbContext db = _createContext();
            Vehicle? vehicle = db.Vehicles.AsNoTracking().FirstOrDefault(v => v.Id == id);
            if (vehicle != null)
                AttachStockParts(db, new List<Vehicle> { vehicle });
            return vehicle;
        }

        public void Add(Vehicle vehicle)
        {
            using TuneShopDbContext db = _createContext();
            db.Vehicles.Add(vehicle);
            db.SaveChanges();

            // The parts need the car's new Id, so they are saved second.
            SaveStockParts(db, vehicle);
            db.SaveChanges();
        }

        public void Update(Vehicle vehicle)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.Vehicles.Any(v => v.Id == vehicle.Id))
                throw new InvalidOperationException("Vehicle not found.");

            db.Vehicles.Update(vehicle);

            // Factory parts the car no longer has are removed; the others are added or updated.
            HashSet<int> kept = vehicle.StockParts.Where(p => p.Id != 0).Select(p => p.Id).ToHashSet();
            List<Part> removed = db.Parts
                .Where(p => EF.Property<int?>(p, PartMapping.StockOwner) == vehicle.Id && !kept.Contains(p.Id))
                .ToList();
            db.Parts.RemoveRange(removed);

            SaveStockParts(db, vehicle);
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            Vehicle vehicle = db.Vehicles.Find(id)
                ?? throw new InvalidOperationException("Vehicle not found.");

            if (db.CustomerVehicles.Any(c => c.VehicleId == id))
                throw new InvalidOperationException("This model cannot be deleted: a customer owns one.");

            // The database removes the car's factory parts with it.
            db.Vehicles.Remove(vehicle);
            db.SaveChanges();
        }

        private static void SaveStockParts(TuneShopDbContext db, Vehicle vehicle)
        {
            foreach (Part part in vehicle.StockParts)
            {
                if (part.Id == 0)
                    db.Parts.Add(part);
                else
                    db.Parts.Update(part);

                db.Entry(part).Property(PartMapping.StockOwner).CurrentValue = vehicle.Id;
            }
        }

        // One query for all the cars, instead of one per car.
        private static void AttachStockParts(TuneShopDbContext db, List<Vehicle> vehicles)
        {
            List<int> ids = vehicles.Select(v => v.Id).ToList();
            var rows = db.Parts
                .AsNoTracking()
                .Select(p => new { Owner = EF.Property<int?>(p, PartMapping.StockOwner), Part = p })
                .Where(x => x.Owner != null && ids.Contains(x.Owner.Value))
                .ToList();

            foreach (Vehicle vehicle in vehicles)
            {
                foreach (var row in rows.Where(r => r.Owner == vehicle.Id))
                    vehicle.AddStockPart(row.Part);
            }
        }
    }
}
