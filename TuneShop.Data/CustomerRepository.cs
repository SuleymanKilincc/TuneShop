using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Repositories;

namespace TuneShop.Data
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly Func<TuneShopDbContext> _createContext;

        public CustomerRepository() : this(TuneShopDbContextFactory.Create)
        {
        }

        // Each operation gets its own short-lived context.
        public CustomerRepository(Func<TuneShopDbContext> createContext)
        {
            _createContext = createContext;
        }

        public IReadOnlyList<Customer> GetAll()
        {
            using TuneShopDbContext db = _createContext();
            return db.Customers.AsNoTracking().OrderBy(c => c.FullName).ToList();
        }

        public Customer? GetById(int id)
        {
            using TuneShopDbContext db = _createContext();
            return db.Customers.AsNoTracking().FirstOrDefault(c => c.Id == id);
        }

        public IReadOnlyList<Customer> Search(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return GetAll();

            string pattern = $"%{text.Trim()}%";

            using TuneShopDbContext db = _createContext();
            return db.Customers
                .AsNoTracking()
                // ILike ignores upper and lower case.
                .Where(c => EF.Functions.ILike(c.FullName, pattern) || EF.Functions.ILike(c.Phone, pattern))
                .OrderBy(c => c.FullName)
                .ToList();
        }

        public void Add(Customer customer)
        {
            using TuneShopDbContext db = _createContext();
            EnsurePhoneIsFree(db, customer);
            db.Customers.Add(customer);
            db.SaveChanges();
        }

        public void Update(Customer customer)
        {
            using TuneShopDbContext db = _createContext();
            if (!db.Customers.Any(c => c.Id == customer.Id))
                throw new InvalidOperationException("Customer not found.");

            EnsurePhoneIsFree(db, customer);
            db.Customers.Update(customer);
            db.SaveChanges();
        }

        public void Delete(int id)
        {
            using TuneShopDbContext db = _createContext();
            Customer customer = db.Customers.Find(id)
                ?? throw new InvalidOperationException("Customer not found.");

            // Their cars go with them, but a car with work orders is history that has to stay.
            if (db.WorkOrders.Any(o => o.CustomerVehicle!.CustomerId == id))
                throw new InvalidOperationException("This customer cannot be deleted: one of their cars has work orders.");

            db.Customers.Remove(customer);
            db.SaveChanges();
        }

        // The database would refuse a repeated number too, but this gives a message a person understands.
        private static void EnsurePhoneIsFree(TuneShopDbContext db, Customer customer)
        {
            if (db.Customers.Any(c => c.Phone == customer.Phone && c.Id != customer.Id))
                throw new InvalidOperationException("Another customer already has this phone number.");
        }
    }
}
