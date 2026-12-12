using TuneShop.Core.Dyno;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class BuildSummaryTests
    {
        [Fact]
        public void Summary_MatchesTheIndividualCalculators()
        {
            var build = new Build(TestData.Car());
            build.AddPart(TestData.Turbo());

            BuildSummary summary = BuildSummary.From(build);

            Assert.Equal(build.GetTotalHorsepower(), summary.Horsepower);
            Assert.Equal(build.GetTotalTorque(), summary.Torque);
            Assert.Equal(build.GetTotalWeight(), summary.WeightKg);
            Assert.Equal(PerformanceCalculator.CalculateZeroToHundredSeconds(build), summary.ZeroToHundredSeconds);
            Assert.Equal(PerformanceCalculator.CalculateTopSpeedKmh(build), summary.TopSpeedKmh);
            Assert.Equal(PerformanceCalculator.CalculateRating(build), summary.Rating);
        }

        [Fact]
        public void Turbo_ChangesTheSummaryTheWayYouWouldExpect()
        {
            Vehicle car = TestData.Car();
            BuildSummary stock = BuildSummary.From(new Build(car));

            var tuned = new Build(car);
            tuned.AddPart(TestData.Turbo());
            BuildSummary now = BuildSummary.From(tuned);

            Assert.True(now.Horsepower > stock.Horsepower);
            Assert.True(now.WeightKg > stock.WeightKg);
            Assert.True(now.ZeroToHundredSeconds < stock.ZeroToHundredSeconds);
        }

        [Fact]
        public void BuildWithoutUpgrades_IsTheFactoryCar()
        {
            Vehicle car = TestData.Car();

            BuildSummary summary = BuildSummary.From(new Build(car));

            Assert.Equal(car.Horsepower, summary.Horsepower);
            Assert.Equal(car.Weight, summary.WeightKg);
        }
    }
}
