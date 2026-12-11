using TuneShop.Core.Models;

namespace TuneShop.Core.Repositories
{
    // What the screens can do with customers. They only know this interface,
    // not which database sits behind it.
    public interface ICustomerRepository
    {
        IReadOnlyList<Customer> GetAll();
        Customer? GetById(int id);

        // Matches part of the name or part of the phone number.
        IReadOnlyList<Customer> Search(string text);

        void Add(Customer customer);
        void Update(Customer customer);
        void Delete(int id);
    }
}
