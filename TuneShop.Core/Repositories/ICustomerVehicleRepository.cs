using TuneShop.Core.Models;

namespace TuneShop.Core.Repositories
{
    public interface ICustomerVehicleRepository
    {
        // Each result comes with its catalog model filled in.
        IReadOnlyList<CustomerVehicle> GetByCustomer(int customerId);

        void Add(CustomerVehicle car);
        void Delete(int id);
    }
}
