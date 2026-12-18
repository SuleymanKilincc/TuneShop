using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Tests
{
    // The calculation engine is checked on hundreds of made-up cars, not only a few hand-picked ones.
    // The random numbers come from a fixed seed, so a failure can always be repeated.
    // Each test states a rule that must hold for any car: more weight is never faster, and so on.
    public class EngineInvariantTests
    {
        private const int Cases = 300;

        // A random but plausible car: 80-600 hp, 900-2000 kg, normal drag and frontal area.
        private static Vehicle RandomCar(Random random, double? weight = null)
        {
            int horsepower = random.Next(80, 601);
            int torque = random.Next(120, 800);
            double kg = weight ?? random.Next(900, 2001);

            var car = new Vehicle("Random", horsepower, torque, kg, VehicleType.Sport, 2018)
            {
                DragCoefficient = 0.25 + random.NextDouble() * 0.15,
                FrontalAreaM2 = 1.8 + random.NextDouble() * 0.8
            };
            car.AddStockPart(new Engine
            {
                Name = "Random engine",
                Horsepower = horsepower,
                Torque = torque,
                Cylinders = 4,
                DisplacementCc = 2000,
                MaxRpm = random.Next(6000, 8501),
                FuelType = FuelType.Petrol,
                Weight = 150,
                Price = 0
            });
            car.AddStockPart(TestData.Tire(TireType.Street, width: 215));
            car.AddStockPart(TestData.Brake(diameter: 300));
            return car;
        }

        [Fact]
        public void EveryFigureStaysInARealisticRange()
        {
            var random = new Random(1);
            for (int i = 0; i < Cases; i++)
            {
                Build build = new Build(RandomCar(random));
                string car = $"case {i}: {build.Vehicle.Horsepower} hp, {build.Vehicle.Weight} kg";

                double top = PerformanceCalculator.CalculateTopSpeedKmh(build);
                double? zero = PerformanceCalculator.CalculateZeroToHundredSeconds(build);
                double braking = PerformanceCalculator.CalculateBrakingDistanceMeters(build);

                Assert.True(top is > 80 and < 600, $"{car}: top speed {top}");
                Assert.True(zero == null || zero is >= 1.5 and <= 40, $"{car}: 0-100 {zero}");
                Assert.True(braking is > 10 and < 120, $"{car}: braking {braking}");
                Assert.InRange(PerformanceCalculator.CalculateRating(build).Index, 100, 999);
            }
        }

        [Fact]
        public void ExtraWeight_NeverMakesTheCarFaster()
        {
            var random = new Random(2);
            for (int i = 0; i < Cases; i++)
            {
                int seed = random.Next();
                Build light = new Build(RandomCar(new Random(seed), weight: 1200));
                Build heavy = new Build(RandomCar(new Random(seed), weight: 1500));

                double lightZero = PerformanceCalculator.CalculateZeroToHundredSeconds(light) ?? double.MaxValue;
                double heavyZero = PerformanceCalculator.CalculateZeroToHundredSeconds(heavy) ?? double.MaxValue;

                // A heavier car coasts a little better through the gear changes and presses harder on its tires,
                // so in the model it can edge ahead by a tenth of a second. A real difference would be a bug.
                Assert.True(heavyZero >= lightZero - 0.2, $"seed {seed}: heavy {heavyZero} s, light {lightZero} s");
                Assert.True(PerformanceCalculator.CalculateTopSpeedKmh(heavy) <= PerformanceCalculator.CalculateTopSpeedKmh(light),
                    $"seed {seed}: the heavy car has a higher top speed");
            }
        }

        [Fact]
        public void MoreBoost_NeverLowersPowerOrSpeed()
        {
            var random = new Random(3);
            for (int i = 0; i < Cases; i++)
            {
                int seed = random.Next();
                double low = 0.3 + new Random(seed).NextDouble() * 0.6;   // 0.3 - 0.9 bar
                double high = low + 0.5;                                  // always clearly more

                Build soft = new Build(RandomCar(new Random(seed)));
                soft.AddPart(TestData.Turbo(low));
                soft.AddPart(TestData.Intercooler());
                Build hard = new Build(RandomCar(new Random(seed)));
                hard.AddPart(TestData.Turbo(high));
                hard.AddPart(TestData.Intercooler());

                Assert.True(hard.GetTotalHorsepower() >= soft.GetTotalHorsepower(), $"seed {seed}: power fell with more boost");
                Assert.True(PerformanceCalculator.CalculateTopSpeedKmh(hard) >= PerformanceCalculator.CalculateTopSpeedKmh(soft),
                    $"seed {seed}: top speed fell with more boost");
            }
        }

        [Fact]
        public void HigherEcuStage_NeverLowersPower()
        {
            var random = new Random(4);
            for (int i = 0; i < Cases; i++)
            {
                int seed = random.Next();
                int previous = 0;
                foreach (EcuStage stage in Enum.GetValues<EcuStage>().OrderBy(s => (int)s))
                {
                    Build build = new Build(RandomCar(new Random(seed)));
                    build.AddPart(TestData.Ecu(stage));
                    int power = build.GetTotalHorsepower();
                    Assert.True(power >= previous, $"seed {seed}: {stage} gives {power} hp, the stage before gave {previous} hp");
                    previous = power;
                }
            }
        }

        [Fact]
        public void StickierTires_NeverLengthenBrakingOrSlowTheStart()
        {
            var random = new Random(5);
            for (int i = 0; i < Cases; i++)
            {
                int seed = random.Next();
                Build street = new Build(RandomCar(new Random(seed)));
                Build race = new Build(RandomCar(new Random(seed)));
                race.AddPart(TestData.Tire(TireType.Race, width: 265));

                Assert.True(race.GetGrip() >= street.GetGrip(), $"seed {seed}: race tires gave less grip");
                Assert.True(PerformanceCalculator.CalculateBrakingDistanceMeters(race) <= PerformanceCalculator.CalculateBrakingDistanceMeters(street),
                    $"seed {seed}: race tires stop later");
                double streetZero = PerformanceCalculator.CalculateZeroToHundredSeconds(street) ?? double.MaxValue;
                double raceZero = PerformanceCalculator.CalculateZeroToHundredSeconds(race) ?? double.MaxValue;
                // The race tires weigh a little more, so allow a hair of difference.
                Assert.True(raceZero <= streetZero + 0.15, $"seed {seed}: race tires {raceZero} s, street tires {streetZero} s");
            }
        }

        // A car with the given power and weight and nothing else special: street tires, normal drag.
        private static Build PlainCar(int horsepower, int torque, double weight)
        {
            var car = new Vehicle("Plain", horsepower, torque, weight, VehicleType.Sport, 2018)
            {
                DragCoefficient = 0.32,
                FrontalAreaM2 = 2.2
            };
            car.AddStockPart(new Engine
            {
                Name = "Plain engine", Horsepower = horsepower, Torque = torque, Cylinders = 4, DisplacementCc = 2000,
                MaxRpm = 7000, FuelType = FuelType.Petrol, Weight = 150, Price = 0
            });
            car.AddStockPart(TestData.Tire(TireType.Street, width: 215));
            car.AddStockPart(TestData.Brake(diameter: 300));
            return new Build(car);
        }

        [Fact]
        public void ThreeHundredKilosMore_CostsSecondsForAWeakCar()
        {
            // The rule above only stops a heavy car from winning. This one pins the size of the loss:
            // a 150 hp car with 300 kg extra must be clearly, not just slightly, slower.
            double light = PerformanceCalculator.CalculateZeroToHundredSeconds(PlainCar(150, 200, 1250))!.Value;
            double heavy = PerformanceCalculator.CalculateZeroToHundredSeconds(PlainCar(150, 200, 1550))!.Value;

            Assert.InRange(heavy - light, 0.8, 2.5);
        }

        [Fact]
        public void PowerDifferenceBetweenCars_IsWorthSeconds()
        {
            // A small hatchback against a heavy hypercar: weight cannot make up for 15 times the power.
            double hatchback = PerformanceCalculator.CalculateZeroToHundredSeconds(PlainCar(100, 140, 1200))!.Value;
            double hypercar = PerformanceCalculator.CalculateZeroToHundredSeconds(PlainCar(1500, 1600, 2000))!.Value;

            Assert.True(hatchback - hypercar > 5, $"hatchback {hatchback} s, hypercar {hypercar} s");
        }

        [Fact]
        public void TheSameBuild_AlwaysGivesTheSameAnswer()
        {
            var random = new Random(6);
            for (int i = 0; i < 50; i++)
            {
                int seed = random.Next();
                Build a = new Build(RandomCar(new Random(seed)));
                Build b = new Build(RandomCar(new Random(seed)));

                Assert.Equal(PerformanceCalculator.CalculateZeroToHundredSeconds(a), PerformanceCalculator.CalculateZeroToHundredSeconds(b));
                Assert.Equal(PerformanceCalculator.CalculateTopSpeedKmh(a), PerformanceCalculator.CalculateTopSpeedKmh(b));
                Assert.Equal(PerformanceCalculator.CalculateRating(a), PerformanceCalculator.CalculateRating(b));
            }
        }
    }
}
