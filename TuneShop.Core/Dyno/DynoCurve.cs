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
    }
}
