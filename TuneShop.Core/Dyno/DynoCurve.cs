namespace TuneShop.Core.Dyno
{
    // The result of a dyno run: power and torque at every engine speed, idle to redline.
    public class DynoCurve
    {
        public IReadOnlyList<DynoPoint> Points { get; }

        public DynoCurve(IReadOnlyList<DynoPoint> points)
        {
            if (points.Count == 0)
                throw new ArgumentException("A dyno curve needs at least one point.", nameof(points));

            Points = points;
        }

        public int RedlineRpm => Points[^1].Rpm;

        public DynoPoint PeakPower => Points.MaxBy(p => p.Horsepower)!;

        public DynoPoint PeakTorque => Points.MaxBy(p => p.Torque)!;

        // Torque between two measured points is a straight line; outside the curve it stays at the end value.
        public double TorqueAt(double rpm)
        {
            if (rpm <= Points[0].Rpm)
                return Points[0].Torque;
            if (rpm >= RedlineRpm)
                return Points[^1].Torque;

            DynoPoint upper = Points.First(p => p.Rpm >= rpm);
            DynoPoint lower = Points.Last(p => p.Rpm <= rpm);
            if (upper.Rpm == lower.Rpm)
                return lower.Torque;

            double share = (rpm - lower.Rpm) / (upper.Rpm - lower.Rpm);
            return lower.Torque + (upper.Torque - lower.Torque) * share;
        }
    }
}
