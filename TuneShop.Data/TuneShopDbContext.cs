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
        public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
        public DbSet<WorkOrderLine> WorkOrderLines => Set<WorkOrderLine>();
        public DbSet<Appointment> Appointments => Set<Appointment>();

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
                vehicle.Property(v => v.Drivetrain).HasConversion<string>().HasMaxLength(10);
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

            modelBuilder.Entity<WorkOrder>(order =>
            {
                order.Property(o => o.HourlyRate).HasPrecision(12, 2);
                order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

                // The totals are worked out from the lines, so they are not stored.
                order.Ignore(o => o.PartsTotal);
                order.Ignore(o => o.LaborHours);
                order.Ignore(o => o.LaborTotal);
                order.Ignore(o => o.GrandTotal);

                // A car with work orders cannot be deleted: the history must stay readable.
                order.HasOne(o => o.CustomerVehicle).WithMany().HasForeignKey(o => o.CustomerVehicleId).OnDelete(DeleteBehavior.Restrict);
                order.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.WorkOrderId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<WorkOrderLine>(line =>
            {
                line.Property(l => l.PartName).HasMaxLength(100);
                line.Property(l => l.Category).HasConversion<string>().HasMaxLength(20);
                line.Property(l => l.Price).HasPrecision(12, 2);
                line.Property(l => l.LaborHours).HasPrecision(5, 2);

                // The part may be removed from the catalog later; the line keeps its name and price.
                line.HasOne<Part>().WithMany().HasForeignKey(l => l.PartId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Appointment>(appointment =>
            {
                appointment.Property(a => a.Note).HasMaxLength(200);
                appointment.HasIndex(a => a.Start);

                // A car that is removed takes its bookings with it; they are plans, not history.
                appointment.HasOne(a => a.CustomerVehicle).WithMany().HasForeignKey(a => a.CustomerVehicleId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.MapParts();
        }
    }
}
