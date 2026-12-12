using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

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
        public DbSet<CustomerVehicle> CustomerVehicles => Set<CustomerVehicle>();
        public DbSet<Part> Parts => Set<Part>();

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

            modelBuilder.Entity<CustomerVehicle>(car =>
            {
                car.Property(c => c.Plate).HasMaxLength(10);
                car.HasIndex(c => c.Plate).IsUnique();

                // Deleting a customer removes their cars too.
                car.HasOne(c => c.Customer).WithMany().HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Cascade);

                // A catalog model cannot be deleted while someone owns one.
                car.HasOne(c => c.Vehicle).WithMany().HasForeignKey(c => c.VehicleId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.MapParts();
        }
    }
}
