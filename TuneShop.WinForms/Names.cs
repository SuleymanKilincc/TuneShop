using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.WinForms;

// The Turkish words shown on screen for things the code calls by English names.
public static class Names
{
    public static string Of(PartCategory category) => category switch
    {
        PartCategory.Engine => "Motor",
        PartCategory.Tire => "Lastik",
        PartCategory.Brake => "Fren",
        PartCategory.Turbo => "Turbo",
        PartCategory.Intercooler => "Intercooler",
        PartCategory.Intake => "Hava filtresi",
        PartCategory.Exhaust => "Egzoz",
        PartCategory.EcuSoftware => "ECU yazılımı",
        PartCategory.Transmission => "Şanzıman",
        PartCategory.Suspension => "Süspansiyon",
        PartCategory.Wheel => "Jant",
        PartCategory.WeightReduction => "Ağırlık azaltma",
        PartCategory.Paint => "Boya",
        PartCategory.Spoiler => "Spoiler",
        PartCategory.BodyKit => "Body kit",
        _ => category.ToString()
    };

    public static string Of(VehicleType type) => type switch
    {
        VehicleType.Street => "Sokak",
        VehicleType.Sport => "Spor",
        VehicleType.Race => "Yarış",
        _ => type.ToString()
    };

    public static string Of(Drivetrain drivetrain) => drivetrain switch
    {
        Drivetrain.Rwd => "Arkadan itişli",
        Drivetrain.Fwd => "Önden çekişli",
        Drivetrain.Awd => "Dört çeker",
        _ => drivetrain.ToString()
    };

    public static string Of(WorkOrderStatus status) => status switch
    {
        WorkOrderStatus.Quote => "Teklif",
        WorkOrderStatus.Approved => "Onaylandı",
        WorkOrderStatus.Completed => "Tamamlandı",
        WorkOrderStatus.Cancelled => "İptal",
        _ => status.ToString()
    };

    // The label of one field of a part. The same property name can mean different things
    // (a brake disc is measured in mm, a wheel in inches), so the part class is needed too.
    public static string Caption(Type partType, string property) => property switch
    {
        nameof(Part.Name) => "Ad",
        nameof(Part.Price) => "Fiyat",
        nameof(Part.Weight) => "Ağırlık (kg)",
        nameof(Part.LaborHours) => "İşçilik (saat)",
        nameof(Engine.Cylinders) => "Silindir sayısı",
        nameof(Engine.DisplacementCc) => "Hacim (cc)",
        nameof(Engine.Horsepower) => "Güç (hp)",
        nameof(Engine.Torque) => "Tork (Nm)",
        nameof(Engine.MaxRpm) => "Maks. devir (rpm)",
        nameof(Engine.FuelType) => "Yakıt",
        nameof(Turbo.BoostBar) => "Basınç (bar)",
        nameof(Intercooler.TemperatureDropC) => "Soğutma (°C)",
        nameof(Intake.IntakeType) => "Filtre tipi",
        nameof(Exhaust.ExhaustType) => "Egzoz tipi",
        nameof(EcuSoftware.Stage) => "Aşama",
        nameof(Transmission.TransmissionType) => "Şanzıman tipi",
        nameof(Transmission.GearCount) => "Vites sayısı",
        nameof(Suspension.SuspensionType) => "Süspansiyon tipi",
        nameof(Suspension.DropMm) => "Alçalma (mm)",
        nameof(Brake.PadThickness) => "Balata kalınlığı (mm)",
        nameof(Brake.RotorThickness) => "Disk kalınlığı (mm)",
        nameof(Brake.BrakeType) => "Fren tipi",
        nameof(Wheel.Material) => "Malzeme",
        nameof(Tire.Width) => "Genişlik (mm)",
        nameof(Tire.AspectRatio) => "Yanak oranı (%)",
        nameof(Tire.TireType) => "Lastik tipi",
        nameof(WeightReduction.Level) => "Seviye",
        nameof(Spoiler.SpoilerType) => "Spoiler tipi",
        nameof(BodyKit.BodyKitType) => "Body kit tipi",
        nameof(Paint.Color) => "Renk",
        nameof(Paint.Finish) => "Yüzey",
        "Diameter" => partType == typeof(Brake) ? "Disk çapı (mm)" : "Çap (inç)",
        _ => property
    };
}
