using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Turbo : Part, IPowerModifier
    {
        private const double MaxBoostBar = 3;

        private double _boostBar;
        public required double BoostBar
        {
            get => _boostBar;
            set
            {
                if (value <= 0 || value > MaxBoostBar)
                    throw new ArgumentOutOfRangeException(nameof(value), $"Boost must be above 0 and at most {MaxBoostBar} bar.");
                _boostBar = value;
            }
        }

        public override PartCategory Category => PartCategory.Turbo;

        // Simplified estimate: every bar of boost adds a fixed share of the engine's output.
        public double PowerGainPercent => BoostBar * 50;
        public double TorqueGainPercent => BoostBar * 55;

        public override string Describe()
        {
            return $"Turbo: {Name}, {BoostBar} bar, +{PowerGainPercent:0}% power, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return Math.Clamp((int)Math.Round(40 + BoostBar * 30), 0, 100);
        }
    }
}
