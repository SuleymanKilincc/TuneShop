using TuneShop.Core.Models;

namespace TuneShop.Core.Dyno
{
    // Everything the calculation engine says about a build, in one place, so a screen,
    // a quote or a report all show the same numbers. The values are not rounded.
    public record BuildSummary(
        int Horsepower,
        int Torque,
        double WeightKg,
        double? ZeroToHundredSeconds,
        double TopSpeedKmh,
        double BrakingMeters,
        double Grip,
        PerformanceRating Rating)
    {
        public static BuildSummary From(Build build)
        {
            return new BuildSummary(
                build.GetTotalHorsepower(),
                build.GetTotalTorque(),
                build.GetTotalWeight(),
                PerformanceCalculator.CalculateZeroToHundredSeconds(build),
                PerformanceCalculator.CalculateTopSpeedKmh(build),
                PerformanceCalculator.CalculateBrakingDistanceMeters(build),
                build.GetGrip(),
                PerformanceCalculator.CalculateRating(build));
        }
    }
}
