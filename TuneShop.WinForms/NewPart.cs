using TuneShop.Core.Enums;
using TuneShop.Core.Parts;

namespace TuneShop.WinForms;

// A new part of the chosen kind, filled with sensible values so the edit form starts valid.
public static class NewPart
{
    public static Part Create(PartCategory category) => category switch
    {
        PartCategory.Engine => new Engine { Name = "Yeni motor", Price = 10000, Weight = 150, LaborHours = 14, Cylinders = 4, DisplacementCc = 2000, Horsepower = 150, Torque = 200, MaxRpm = 6500, FuelType = FuelType.Petrol },
        PartCategory.Turbo => new Turbo { Name = "Yeni turbo", Price = 3000, Weight = 15, LaborHours = 8, BoostBar = 0.8 },
        PartCategory.Intercooler => new Intercooler { Name = "Yeni intercooler", Price = 1000, Weight = 7, LaborHours = 3, TemperatureDropC = 30 },
        PartCategory.Intake => new Intake { Name = "Yeni hava filtresi", Price = 300, Weight = 2, LaborHours = 1, IntakeType = IntakeType.ColdAir },
        PartCategory.Exhaust => new Exhaust { Name = "Yeni egzoz", Price = 1500, Weight = 14, LaborHours = 2.5m, ExhaustType = ExhaustType.CatBack },
        PartCategory.EcuSoftware => new EcuSoftware { Name = "Yeni ECU yazılımı", Price = 800, Weight = 0, LaborHours = 1.5m, Stage = EcuStage.Stage1 },
        PartCategory.Transmission => new Transmission { Name = "Yeni şanzıman", Price = 5000, Weight = 50, LaborHours = 8, TransmissionType = TransmissionType.Manual, GearCount = 6 },
        PartCategory.Suspension => new Suspension { Name = "Yeni süspansiyon", Price = 2000, Weight = 20, LaborHours = 4, SuspensionType = SuspensionType.Coilover, DropMm = 30 },
        PartCategory.Brake => new Brake { Name = "Yeni fren seti", Price = 3000, Weight = 20, LaborHours = 3, Diameter = 340, PadThickness = 12, RotorThickness = 28, BrakeType = BrakeType.Sport },
        PartCategory.Wheel => new Wheel { Name = "Yeni jant", Price = 3000, Weight = 45, LaborHours = 1, Material = WheelMaterial.Alloy, Diameter = 17 },
        PartCategory.Tire => new Tire { Name = "Yeni lastik", Price = 1500, Weight = 34, LaborHours = 1, Width = 225, AspectRatio = 45, Diameter = 17, TireType = TireType.Sport },
        PartCategory.WeightReduction => new WeightReduction { Name = "Yeni ağırlık azaltma", Price = 1000, Weight = 5, LaborHours = 3, Level = WeightReductionLevel.Street },
        PartCategory.Spoiler => new Spoiler { Name = "Yeni spoiler", Price = 500, Weight = 3, LaborHours = 1, SpoilerType = SpoilerType.Lip },
        PartCategory.BodyKit => new BodyKit { Name = "Yeni body kit", Price = 3000, Weight = 15, LaborHours = 8, BodyKitType = BodyKitType.Street },
        PartCategory.Paint => new Paint { Name = "Yeni boya", Price = 1500, Weight = 0, LaborHours = 12, Color = "Beyaz", Finish = PaintFinish.Solid },
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };
}
