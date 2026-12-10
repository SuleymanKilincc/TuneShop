using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class PerformanceTests
    {
        private static Build StockBuild() => new Build(TestData.Car());

        private static Build TunedBuild()
        {
            Build build = StockBuild();
            build.AddPart(TestData.Turbo());
            build.AddPart(TestData.Ecu(EcuStage.Stage2));
            build.AddPart(TestData.Tire(TireType.Race, width: 265));
            return build;
        }

        [Fact]
        public void DynoCurve_PeaksMatchTheBuild()
        {
            Build build = TunedBuild();

            DynoCurve curve = DynoCalculator.Calculate(build);

            Assert.Equal(build.GetTotalHorsepower(), curve.PeakPower.Horsepower, tolerance: 0.2);
            Assert.Equal(build.GetTotalTorque(), curve.PeakTorque.Torque, tolerance: 0.2);
        }

        [Fact]
        public void StockCar_FiguresAreRealistic()
        {
            Build build = StockBuild();

            Assert.InRange(PerformanceCalculator.CalculateTopSpeedKmh(build), 220, 245);
            Assert.InRange(PerformanceCalculator.CalculateZeroToHundredSeconds(build)!.Value, 6, 8);
            Assert.Equal(40.6, PerformanceCalculator.CalculateBrakingDistanceMeters(build));
            Assert.Equal(0.88, build.GetGrip());
        }

        [Fact]
        public void Tuning_ImprovesEveryRoadFigure()
        {
            Build stock = StockBuild();
            Build tuned = TunedBuild();

            Assert.True(PerformanceCalculator.CalculateTopSpeedKmh(tuned) > PerformanceCalculator.CalculateTopSpeedKmh(stock));
            Assert.True(PerformanceCalculator.CalculateZeroToHundredSeconds(tuned) < PerformanceCalculator.CalculateZeroToHundredSeconds(stock));
            Assert.True(PerformanceCalculator.CalculateBrakingDistanceMeters(tuned) < PerformanceCalculator.CalculateBrakingDistanceMeters(stock));
            Assert.True(tuned.GetGrip() > stock.GetGrip());
        }

        [Fact]
        public void Rating_TunedCarGetsHigherClass()
        {
            PerformanceRating stock = PerformanceCalculator.CalculateRating(StockBuild());
            PerformanceRating tuned = PerformanceCalculator.CalculateRating(TunedBuild());

            Assert.Equal(PerformanceClass.C, stock.Class);
            Assert.True(tuned.Class > stock.Class);
        }

        [Fact]
        public void ZeroToHundred_CarThatCannotReachIt_IsNull()
        {
            Vehicle weak = new Vehicle("City Mouse", 15, 30, 900, VehicleType.Street, 1990);

            Assert.Null(PerformanceCalculator.CalculateZeroToHundredSeconds(new Build(weak)));
        }
    }
}
