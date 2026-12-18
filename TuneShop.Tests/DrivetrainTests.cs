using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class DrivetrainTests
    {
        // The same strong car on ordinary street tires, only the driven wheels differ.
        private static Build Strong(Drivetrain drivetrain)
        {
            Vehicle car = TestData.Car();
            car.Drivetrain = drivetrain;
            var build = new Build(car);
            build.AddPart(TestData.Turbo(1.2));
            build.AddPart(TestData.Intercooler());
            build.AddPart(TestData.Ecu(TuneShop.Core.Enums.EcuStage.Stage2));
            return build;
        }

        [Fact]
        public void ACarIsRearWheelDriveUnlessItSaysOtherwise()
        {
            Assert.Equal(Drivetrain.Rwd, TestData.Car().Drivetrain);
        }

        [Fact]
        public void StrongCar_LaunchesBestOnAllWheelsAndWorstOnTheFront()
        {
            double awd = PerformanceCalculator.CalculateZeroToHundredSeconds(Strong(Drivetrain.Awd))!.Value;
            double rwd = PerformanceCalculator.CalculateZeroToHundredSeconds(Strong(Drivetrain.Rwd))!.Value;
            double fwd = PerformanceCalculator.CalculateZeroToHundredSeconds(Strong(Drivetrain.Fwd))!.Value;

            Assert.True(awd < rwd, $"AWD {awd} s, RWD {rwd} s");
            Assert.True(rwd < fwd, $"RWD {rwd} s, FWD {fwd} s");
        }

        [Fact]
        public void TopSpeed_FollowsTheLossInTheDrivetrain()
        {
            double awd = PerformanceCalculator.CalculateTopSpeedKmh(Strong(Drivetrain.Awd));
            double rwd = PerformanceCalculator.CalculateTopSpeedKmh(Strong(Drivetrain.Rwd));
            double fwd = PerformanceCalculator.CalculateTopSpeedKmh(Strong(Drivetrain.Fwd));

            // More shafts and gears lose more power, so the all-wheel-drive car tops out a little lower.
            Assert.True(awd < rwd && rwd < fwd, $"AWD {awd}, RWD {rwd}, FWD {fwd}");
        }

        [Fact]
        public void AllWheelDrive_HelpsMoreTheMorePowerThereIs()
        {
            Build Stock(Drivetrain d)
            {
                Vehicle car = TestData.Car();
                car.Drivetrain = d;
                return new Build(car);
            }

            double stockGain = PerformanceCalculator.CalculateZeroToHundredSeconds(Stock(Drivetrain.Rwd))!.Value
                               - PerformanceCalculator.CalculateZeroToHundredSeconds(Stock(Drivetrain.Awd))!.Value;
            double strongGain = PerformanceCalculator.CalculateZeroToHundredSeconds(Strong(Drivetrain.Rwd))!.Value
                                - PerformanceCalculator.CalculateZeroToHundredSeconds(Strong(Drivetrain.Awd))!.Value;

            // The more power there is to put down, the more the extra driven wheels are worth.
            Assert.InRange(stockGain, 0, 0.8);
            Assert.True(strongGain > stockGain, $"strong car gains {strongGain} s, stock car {stockGain} s");
        }
    }
}
