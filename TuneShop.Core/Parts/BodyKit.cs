using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // Bumpers, skirts and arches. Unlike paint, the shape changes how the car drives,
    // and not always for the better.
    public class BodyKit : Part, IHandlingModifier, ITopSpeedModifier
    {
        public required BodyKitType BodyKitType { get; set; }

        public override PartCategory Category => PartCategory.BodyKit;

        // Simplified estimates. Street only changes the looks; Show adds drag for nothing;
        // LowDrag smooths the air; Aero and WideBody buy grip with top speed.
        public double HandlingGainPercent => BodyKitType switch
        {
            BodyKitType.Aero => 6,
            BodyKitType.WideBody => 9,
            _ => 0
        };

        public double TopSpeedChangePercent => BodyKitType switch
        {
            BodyKitType.Show => -3,
            BodyKitType.LowDrag => 3,
            BodyKitType.Aero => -2,
            BodyKitType.WideBody => -5,
            _ => 0
        };

        public override string Describe()
        {
            return $"Body kit: {Name}, {BodyKitType}, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return BodyKitType switch
            {
                BodyKitType.Show => 20,
                BodyKitType.LowDrag => 65,
                BodyKitType.Aero => 75,
                BodyKitType.WideBody => 80,
                _ => 40
            };
        }
    }
}
