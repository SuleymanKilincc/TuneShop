using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Dyno
{
    // Turns the build's two headline figures (peak torque, peak horsepower) into a full curve.
    // This is a simplified model, not a measurement: torque is a smooth hill around one engine speed,
    // and power follows from torque and speed.
    public static class DynoCalculator
    {
        private const int IdleRpm = 1000;
        private const int DefaultRedlineRpm = 6500;

        // Metric horsepower from Nm and rpm.
        private const double PowerFactor = 7121.0;

        // A turbo engine reaches its torque peak earlier than a naturally aspirated one.
        private const double TurboPeakFraction = 0.50;
        private const double AspiratedPeakFraction = 0.65;

        // How sharply torque falls away from its peak. Zero would be a flat line.
        private const double MaxFalloff = 2.3;

        public static DynoCurve Calculate(Build build, int stepRpm = 250)
        {
            if (stepRpm <= 0)
                throw new ArgumentOutOfRangeException(nameof(stepRpm), "Step must be positive.");

            double peakTorque = build.GetTotalTorque();
            double targetPower = build.GetTotalHorsepower();
            if (peakTorque <= 0 || targetPower <= 0)
                throw new InvalidOperationException("The build must make power and torque to be put on the dyno.");

            int redline = (build.GetInstalledPart(PartCategory.Engine) as Engine)?.MaxRpm ?? DefaultRedlineRpm;

            // Even with torque held flat to the redline, this much power needs this many rpm.
            // A build with more power than that has to rev higher.
            double neededRpm = targetPower * PowerFactor / peakTorque;
            if (neededRpm > redline)
                redline = (int)(Math.Ceiling(neededRpm / stepRpm) * stepRpm);

            double fraction = build.HasTurbo() ? TurboPeakFraction : AspiratedPeakFraction;
            int peakRpm = (int)(Math.Round(redline * fraction / stepRpm) * stepRpm);

            List<int> speeds = GetSpeeds(redline, stepRpm);
            double falloff = FindFalloff(speeds, peakTorque, peakRpm, redline, targetPower);

            List<DynoPoint> points = speeds
                .Select(rpm =>
                {
                    double torque = TorqueAt(rpm, peakTorque, peakRpm, redline, falloff);
                    return new DynoPoint(rpm, Math.Round(torque * rpm / PowerFactor, 1), Math.Round(torque, 1));
                })
                .ToList();

            return new DynoCurve(points);
        }

        private static List<int> GetSpeeds(int redline, int stepRpm)
        {
            List<int> speeds = new List<int>();
            for (int rpm = IdleRpm; rpm < redline; rpm += stepRpm)
                speeds.Add(rpm);

            speeds.Add(redline);
            return speeds;
        }

        private static double TorqueAt(int rpm, double peakTorque, int peakRpm, int redline, double falloff)
        {
            double distance = (double)(rpm - peakRpm) / redline;
            return peakTorque * Math.Max(0, 1 - falloff * distance * distance);
        }

        private static double MaxPower(List<int> speeds, double peakTorque, int peakRpm, int redline, double falloff)
        {
            return speeds.Max(rpm => TorqueAt(rpm, peakTorque, peakRpm, redline, falloff) * rpm / PowerFactor);
        }

        // Peak power only gets lower as the hill gets narrower, so search for the width
        // that makes the curve peak exactly at the build's horsepower.
        private static double FindFalloff(List<int> speeds, double peakTorque, int peakRpm, int redline, double targetPower)
        {
            if (MaxPower(speeds, peakTorque, peakRpm, redline, MaxFalloff) >= targetPower)
                return MaxFalloff;

            double low = 0;
            double high = MaxFalloff;
            for (int i = 0; i < 60; i++)
            {
                double middle = (low + high) / 2;
                if (MaxPower(speeds, peakTorque, peakRpm, redline, middle) >= targetPower)
                    low = middle;
                else
                    high = middle;
            }

            return low;
        }
    }
}
