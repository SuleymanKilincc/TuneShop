using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Intercooler : Part, IPowerModifier
    {
        private const double MaxTemperatureDropC = 100;

        private double _temperatureDropC;
        public required double TemperatureDropC
        {
            get => _temperatureDropC;
            set
            {
                if (value <= 0 || value > MaxTemperatureDropC)
                    throw new ArgumentOutOfRangeException(nameof(value), $"Temperature drop must be above 0 and at most {MaxTemperatureDropC} °C.");
                _temperatureDropC = value;
            }
        }

        public override PartCategory Category => PartCategory.Intercooler;

        // It cools the air coming out of a turbo, so without one it does nothing.
        public override PartCategory? RequiredCategory => PartCategory.Turbo;

        // Simplified estimate: cooler air is denser, roughly 1% more output per 5 °C.
        public double PowerGainPercent => TemperatureDropC / 5;
        public double TorqueGainPercent => TemperatureDropC / 5;

        public override string Describe()
        {
            return $"Intercooler: {Name}, -{TemperatureDropC} °C, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return Math.Clamp((int)Math.Round(40 + TemperatureDropC), 0, 100);
        }
    }
}
