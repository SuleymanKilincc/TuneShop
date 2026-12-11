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
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();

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

            modelBuilder.Entity<Vehicle>(vehicle =>
            {
                vehicle.Property(v => v.Model).HasMaxLength(100);

                // Saved as text ("Sport") so the table can be read without knowing the numbers.
                vehicle.Property(v => v.Type).HasConversion<string>().HasMaxLength(20);
            });
        }
    }
}
