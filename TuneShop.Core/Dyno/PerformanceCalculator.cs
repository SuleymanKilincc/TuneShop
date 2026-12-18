using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Dyno
{
    // Road performance figures worked out from a build. Simplified physics, not measurements.
    public static class PerformanceCalculator
    {
        private const double AirDensity = 1.2;          // kg/m3
        private const double RollingResistance = 0.012; // tire on asphalt
        private const double Gravity = 9.81;
        private const double WattsPerHorsepower = 735.5;

        // Spinning wheels, shafts and gears also have to be sped up, which adds to the mass felt.
        private const double RotationalInertia = 1.05;

        // Share of the engine power that reaches the road. Four driven wheels need more shafts and gears, so they lose more.
        private static double Efficiency(Drivetrain drivetrain) => drivetrain switch
        {
            Drivetrain.Fwd => 0.88,
            Drivetrain.Awd => 0.80,
            _ => 0.85
        };

        // The share of the car's weight pressing on the driven wheels while accelerating. Weight shifts to the rear,
        // which helps a rear-wheel-drive car, hurts a front-wheel-drive one, and an all-wheel-drive car uses all of it.
        private static double DrivenWeightShare(Drivetrain drivetrain) => drivetrain switch
        {
            Drivetrain.Fwd => 0.50,
            Drivetrain.Awd => 1.0,
            _ => 0.65
        };

        // Gear one reaches this many times less speed than the top gear at the same engine speed.
        private const double GearSpread = 3.8;

        private const int DefaultGearCount = 6;
        private const int DefaultShiftMs = 400;
        private const double TimeStep = 0.005;
        private const double MaxRunSeconds = 60;

        // Time from standstill to 100 km/h, or null when the car cannot get there.
        public static double? CalculateZeroToHundredSeconds(Build build)
        {
            double target = 100 / 3.6;
            double topSpeed = CalculateTopSpeedKmh(build) / 3.6;
            if (topSpeed <= target)
                return null;

            DynoCurve curve = DynoCalculator.Calculate(build);
            Transmission? gearbox = build.GetInstalledPart(PartCategory.Transmission) as Transmission;
            int gears = gearbox?.GearCount ?? DefaultGearCount;
            double shiftSeconds = (gearbox?.ShiftTimeMs ?? DefaultShiftMs) / 1000.0;

            // Speed at the redline in each gear, spaced evenly in ratio, with the top gear ending at top speed.
            double[] gearTopSpeed = Enumerable.Range(0, gears)
                .Select(g => topSpeed * Math.Pow(GearSpread, -(gears - 1 - g) / (gears - 1.0)))
                .ToArray();

            double mass = build.GetTotalWeight();
            double tractionLimit = build.GetTireGrip() * mass * Gravity * DrivenWeightShare(build.Vehicle.Drivetrain);
            double redlineSpeed = curve.RedlineRpm * 2 * Math.PI / 60;
            int launchRpm = curve.PeakTorque.Rpm;

            double speed = 0;
            double time = 0;
            int gear = 0;
            while (time < MaxRunSeconds)
            {
                double rpm = curve.RedlineRpm * speed / gearTopSpeed[gear];
                if (gear == 0)
                    rpm = Math.Max(rpm, launchRpm); // clutch slip at the start

                if (rpm >= curve.RedlineRpm && gear < gears - 1)
                {
                    // No drive during the shift; only drag and rolling resistance slow the car.
                    speed -= GetResistance(build, speed) / mass * shiftSeconds;
                    time += shiftSeconds;
                    gear++;
                    continue;
                }

                double torque = curve.TorqueAt(Math.Min(rpm, curve.RedlineRpm));
                double driveForce = Math.Min(torque * Efficiency(build.Vehicle.Drivetrain) * redlineSpeed / gearTopSpeed[gear], tractionLimit);
                double acceleration = (driveForce - GetResistance(build, speed)) / (mass * RotationalInertia);

                speed += acceleration * TimeStep;
                time += TimeStep;
                if (speed >= target)
                    return Math.Round(time, 1);
            }

            return null;
        }

        // Combines the four road figures: acceleration 35%, top speed 25%, grip 25%, braking 15%.
        public static PerformanceRating CalculateRating(Build build)
        {
            const double SlowestSeconds = 12; // also used for a car that never reaches 100 km/h

            double acceleration = Score(CalculateZeroToHundredSeconds(build) ?? SlowestSeconds, SlowestSeconds, 2.5);
            double topSpeed = Score(CalculateTopSpeedKmh(build), 120, 400);
            double grip = Score(build.GetGrip(), 0.7, 1.6);
            double braking = Score(CalculateBrakingDistanceMeters(build), 50, 25);

            double total = acceleration * 0.35 + topSpeed * 0.25 + grip * 0.25 + braking * 0.15;
            int index = (int)Math.Round(100 + total * 899);
            return new PerformanceRating(index, GetClass(index));
        }

        // 0 at the worst value and 1 at the best one, whether "best" is the higher or the lower number.
        private static double Score(double value, double worst, double best)
        {
            return Math.Clamp((value - worst) / (best - worst), 0, 1);
        }

        private static PerformanceClass GetClass(int index)
        {
            return index switch
            {
                >= 850 => PerformanceClass.X,
                >= 700 => PerformanceClass.S,
                >= 600 => PerformanceClass.A,
                >= 500 => PerformanceClass.B,
                >= 400 => PerformanceClass.C,
                _ => PerformanceClass.D
            };
        }

        // Distance needed to stop from 100 km/h with the tires at their limit.
        public static double CalculateBrakingDistanceMeters(Build build)
        {
            const double NoBrakeFactor = 1.05;
            double speed = 100 / 3.6;
            double factor = (build.GetInstalledPart(PartCategory.Brake) as Brake)?.StoppingFactor ?? NoBrakeFactor;
            double deceleration = build.GetTireGrip() * factor * Gravity;
            return Math.Round(speed * speed / (2 * deceleration), 1);
        }

        private static double GetResistance(Build build, double speed)
        {
            double dragFactor = 0.5 * AirDensity * build.Vehicle.DragCoefficient * build.Vehicle.FrontalAreaM2;
            return dragFactor * speed * speed + RollingResistance * build.GetTotalWeight() * Gravity;
        }

        // The speed at which the engine can no longer beat air drag and rolling resistance.
        public static double CalculateTopSpeedKmh(Build build)
        {
            double wheelPower = build.GetTotalHorsepower() * WattsPerHorsepower * Efficiency(build.Vehicle.Drivetrain);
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
