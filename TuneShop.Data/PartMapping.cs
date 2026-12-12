using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Data
{
    // All part types share one "Parts" table. The PartType column says which class a row is,
    // and the columns that class does not use stay empty.
    internal static class PartMapping
    {
        // A factory part belongs to one car; the other parts (the ones for sale) leave this empty.
        // It lives only in the database, so the Part class itself knows nothing about it.
        public const string StockOwner = "StockForVehicleId";

        public static void MapParts(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Vehicle>().Ignore(v => v.StockParts);

            modelBuilder.Entity<Part>(part =>
            {
                part.Property<int?>(StockOwner);
                part.HasOne<Vehicle>().WithMany().HasForeignKey(StockOwner).OnDelete(DeleteBehavior.Cascade);

                part.Property(p => p.Name).HasMaxLength(100);
                part.Property(p => p.Price).HasPrecision(12, 2);
                part.Property(p => p.LaborHours).HasPrecision(5, 2);

                part.HasDiscriminator<string>("PartType")
                    .HasValue<Engine>("Engine")
                    .HasValue<Turbo>("Turbo")
                    .HasValue<Intercooler>("Intercooler")
                    .HasValue<Intake>("Intake")
                    .HasValue<Exhaust>("Exhaust")
                    .HasValue<EcuSoftware>("EcuSoftware")
                    .HasValue<Transmission>("Transmission")
                    .HasValue<Suspension>("Suspension")
                    .HasValue<Brake>("Brake")
                    .HasValue<Wheel>("Wheel")
                    .HasValue<Tire>("Tire")
                    .HasValue<WeightReduction>("WeightReduction")
                    .HasValue<Spoiler>("Spoiler")
                    .HasValue<BodyKit>("BodyKit")
                    .HasValue<Paint>("Paint");
            });

            // Choices are saved as text ("Coilover"), like the vehicle type.
            modelBuilder.Entity<Engine>().Property(p => p.FuelType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Intake>().Property(p => p.IntakeType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Exhaust>().Property(p => p.ExhaustType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<EcuSoftware>().Property(p => p.Stage).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Transmission>().Property(p => p.TransmissionType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Suspension>().Property(p => p.SuspensionType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<WeightReduction>().Property(p => p.Level).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Spoiler>().Property(p => p.SpoilerType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<BodyKit>().Property(p => p.BodyKitType).HasConversion<string>().HasMaxLength(20);
            modelBuilder.Entity<Paint>().Property(p => p.Color).HasMaxLength(50);
            modelBuilder.Entity<Paint>().Property(p => p.Finish).HasConversion<string>().HasMaxLength(20);

            // Three classes have a "Diameter", in different units, so each gets its own column name.
            modelBuilder.Entity<Brake>(brake =>
            {
                brake.Property(p => p.Diameter).HasColumnName("DiscDiameterMm");
                brake.Property(p => p.BrakeType).HasConversion<string>().HasMaxLength(20);
            });
            modelBuilder.Entity<Wheel>(wheel =>
            {
                wheel.Property(p => p.Diameter).HasColumnName("WheelDiameterInch");
                wheel.Property(p => p.Material).HasConversion<string>().HasMaxLength(20);
            });
            modelBuilder.Entity<Tire>(tire =>
            {
                tire.Property(p => p.Diameter).HasColumnName("TireDiameterInch");
                tire.Property(p => p.TireType).HasConversion<string>().HasMaxLength(20);
            });
        }
    }
}
