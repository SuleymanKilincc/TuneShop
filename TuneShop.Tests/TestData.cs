using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Tests
{
    // A plain factory car and the parts the tests put on it. Every call gives a fresh object,
    // so one test can never change what another one sees.
    internal static class TestData
    {
        public static Vehicle Car()
        {
            Vehicle car = new Vehicle("Test Coupe", 200, 250, 1250, VehicleType.Sport, 2018);
            car.AddStockPart(new Engine
            {
                Name = "Factory 2.0",
                Horsepower = 200,
                Torque = 250,
                Cylinders = 4,
                DisplacementCc = 1998,
                MaxRpm = 6500,
                FuelType = FuelType.Petrol,
                Weight = 150,
                Price = 0
            });
            car.AddStockPart(Tire(TireType.Street, width: 215));
            car.AddStockPart(Brake(diameter: 300));
            return car;
        }

        public static Tire Tire(TireType type, int width) =>
            new Tire { Name = "Tire", Diameter = 17, Width = width, AspectRatio = 45, TireType = type, Weight = 18, Price = 500 };

        public static Brake Brake(int diameter) =>
            new Brake { Name = "Brake", Diameter = diameter, PadThickness = 12, RotorThickness = 24, BrakeType = BrakeType.Street, Weight = 12, Price = 400 };

        public static Turbo Turbo(double boostBar = 0.8) =>
            new Turbo { Name = "Turbo", BoostBar = boostBar, Weight = 25, Price = 2500, LaborHours = 12 };

        public static Intercooler Intercooler() =>
            new Intercooler { Name = "Intercooler", TemperatureDropC = 40, Weight = 8, Price = 900, LaborHours = 5.5m };

        public static EcuSoftware Ecu(EcuStage stage) =>
            new EcuSoftware { Name = "Map", Stage = stage, Weight = 0, Price = 1500 };
    }
}
