using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;

namespace TuneShop.Data
{
    // The database seen from C#: each DbSet is a table.
    public class TuneShopDbContext : DbContext
    {
        public TuneShopDbContext(DbContextOptions<TuneShopDbContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers => Set<Customer>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(customer =>
            {
                customer.Property(c => c.FullName).HasMaxLength(100);
                customer.Property(c => c.Phone).HasMaxLength(20);
                customer.Property(c => c.Email).HasMaxLength(100);

                // The shop looks customers up by phone, so the same number cannot be saved twice.
                customer.HasIndex(c => c.Phone).IsUnique();
            });
        }
    }
}
