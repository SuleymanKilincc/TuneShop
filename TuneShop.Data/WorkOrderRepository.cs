using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class WorkOrderRepository : IWorkOrderRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public WorkOrderRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        public WorkOrderRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        public IReadOnlyList<WorkOrder> GetAll()
        {
            using TuneShopDbContext db = _createContext();
            return WithDetails(db).AsNoTracking().OrderByDescending(o => o.CreatedAt).ToList();
        }

        public WorkOrder? GetById(int id)
        {
            using TuneShopDbContext db = _createContext();
            return WithDetails(db).AsNoTracking().FirstOrDefault(o => o.Id == id);
        }

        public void Add(WorkOrder order)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.CustomerVehicles.Any(c => c.Id == order.CustomerVehicleId))
                throw new InvalidOperationException("Car not found.");
            if (order.Lines.Count == 0)
                throw new InvalidOperationException("A work order needs at least one part.");

            // The car and its owner already exist; only the order and its lines are new.
            order.CustomerVehicle = null;
            db.WorkOrders.Add(order);
            db.SaveChanges();
        }

        public void UpdateStatus(WorkOrder order)
        {
            using TuneShopDbContext db = _createContext();
            WorkOrder saved = db.WorkOrders.Find(order.Id)
                ?? throw new InvalidOperationException("Work order not found.");

            db.Entry(saved).Property(o => o.Status).CurrentValue = order.Status;
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            WorkOrder order = db.WorkOrders.Find(id)
                ?? throw new InvalidOperationException("Work order not found.");

            db.WorkOrders.Remove(order);
            db.SaveChanges();
        }

        private static IQueryable<WorkOrder> WithDetails(TuneShopDbContext db)
        {
            return db.WorkOrders
                .Include(o => o.Lines)
                .Include(o => o.CustomerVehicle).ThenInclude(c => c!.Vehicle)
                .Include(o => o.CustomerVehicle).ThenInclude(c => c!.Customer);
        }
    }
}
