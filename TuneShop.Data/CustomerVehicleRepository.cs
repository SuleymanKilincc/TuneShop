using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class CustomerVehicleRepository : ICustomerVehicleRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public CustomerVehicleRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        public CustomerVehicleRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        public IReadOnlyList<CustomerVehicle> GetByCustomer(int customerId)
        {
            using TuneShopDbContext db = _createContext();
            return db.CustomerVehicles
                .AsNoTracking()
                .Include(c => c.Vehicle)
                .Where(c => c.CustomerId == customerId)
                .OrderBy(c => c.Plate)
                .ToList();
        }

        public void Add(CustomerVehicle car)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.Customers.Any(c => c.Id == car.CustomerId))
                throw new InvalidOperationException("Customer not found.");
            if (!db.Vehicles.Any(v => v.Id == car.VehicleId))
                throw new InvalidOperationException("Vehicle not found.");
            if (db.CustomerVehicles.Any(c => c.Plate == car.Plate))
                throw new InvalidOperationException("A car with this plate is already registered.");

            // Only this row is new; the customer and the model it points to already exist.
            db.Entry(car).State = EntityState.Added;
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            CustomerVehicle car = db.CustomerVehicles.Find(id)
                ?? throw new InvalidOperationException("Car not found.");

            if (db.WorkOrders.Any(o => o.CustomerVehicleId == id))
                throw new InvalidOperationException("This car cannot be deleted: it has work orders.");

            db.CustomerVehicles.Remove(car);
            db.SaveChanges();
        }
    }
}
