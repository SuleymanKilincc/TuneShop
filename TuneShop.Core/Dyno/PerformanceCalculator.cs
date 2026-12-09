using TuneShop.Core.Models;

namespace TuneShop.Core.Dyno
{
    // Road performance figures worked out from a build. Simplified physics, not measurements.
    public static class PerformanceCalculator
    {
        private const double AirDensity = 1.2;          // kg/m3
        private const double RollingResistance = 0.012; // tire on asphalt
        private const double Gravity = 9.81;
        private const double DrivetrainEfficiency = 0.85;
        private const double WattsPerHorsepower = 735.5;

        // The speed at which the engine can no longer beat air drag and rolling resistance.
        public static double CalculateTopSpeedKmh(Build build)
        {
            double wheelPower = build.GetTotalHorsepower() * WattsPerHorsepower * DrivetrainEfficiency;
            double dragFactor = 0.5 * AirDensity * build.Vehicle.DragCoefficient * build.Vehicle.FrontalAreaM2;
            double rollingForce = RollingResistance * build.GetTotalWeight() * Gravity;

            // Resistance power grows with speed, so search for the speed where it equals the wheel power.
            double low = 0;
            double high = 150; // m/s, far above any road car
            for (int i = 0; i < 60; i++)
            {
                double speed = (low + high) / 2;
                double resistance = dragFactor * speed * speed * speed + rollingForce * speed;
                if (resistance < wheelPower)
                    low = speed;
                else
                    high = speed;
            }

            // Spoilers and body kits add or remove drag on top of this.
            double kmh = low * 3.6 * (1 + build.GetTopSpeedChangePercent() / 100);
            return Math.Round(kmh, 1);
        }
    }
}
