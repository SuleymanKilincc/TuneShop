using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // A spoiler presses the rear down: more grip in corners, more drag on the straight.
    // SpoilerType.None is how a factory spoiler gets taken off.
    public class Spoiler : Part, IHandlingModifier, ITopSpeedModifier
    {
        public required SpoilerType SpoilerType { get; set; }

        public override PartCategory Category => PartCategory.Spoiler;

        // Simplified estimates.
        public double HandlingGainPercent => SpoilerType switch
        {
            SpoilerType.Lip => 3,
            SpoilerType.GtWing => 10,
            _ => 0
        };

        public double TopSpeedChangePercent => SpoilerType switch
        {
            SpoilerType.Lip => -1,
            SpoilerType.GtWing => -5,
            _ => 0
        };

        public override string Describe()
        {
            return $"Spoiler: {Name}, {SpoilerType}, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return SpoilerType switch
            {
                SpoilerType.Lip => 55,
                SpoilerType.GtWing => 80,
                _ => 30
            };
        }
    }
}
