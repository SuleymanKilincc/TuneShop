using TuneShop.Core.Models;

namespace TuneShop.Core.Repositories
{
    public interface IWorkOrderRepository
    {
        // Newest first. Each order comes with its lines, its car, the car's model and the owner.
        IReadOnlyList<WorkOrder> GetAll();
        WorkOrder? GetById(int id);

        void Add(WorkOrder order);

        // Saves the status; the lines of an order never change after it is made.
        void UpdateStatus(WorkOrder order);

        void Delete(int id);
    }
}
