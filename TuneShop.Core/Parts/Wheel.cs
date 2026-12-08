using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // A set of four rims. Weight and price are for the whole set.
    public class Wheel : Part, IHandlingModifier
    {
        private const int MinDiameter = 13;
        private const int MaxDiameter = 22;

        public required WheelMaterial Material { get; set; }

        // In inches; the tires have to be made for the same size.
        private int _diameter;
        public required int Diameter
        {
            get => _diameter;
            set
            {
                if (value < MinDiameter || value > MaxDiameter)
                    throw new ArgumentOutOfRangeException(nameof(value), $"Wheel diameter must be between {MinDiameter} and {MaxDiameter} inches.");
                _diameter = value;
            }
        }

        public override PartCategory Category => PartCategory.Wheel;

        // Simplified estimate: a lighter wheel lets the suspension follow the road better.
        public double HandlingGainPercent => Material switch
        {
            WheelMaterial.Alloy => 2,
            WheelMaterial.Forged => 5,
            _ => 0
        };

        public override string Describe()
        {
            return $"Wheels: {Name}, {Diameter} inch {Material}, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return Material switch
            {
                WheelMaterial.Alloy => 60,
                WheelMaterial.Forged => 85,
                _ => 30
            };
        }
    }
}
