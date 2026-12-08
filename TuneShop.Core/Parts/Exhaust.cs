using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Exhaust : Part, IPowerModifier
    {
        public required ExhaustType ExhaustType { get; set; }

        public override PartCategory Category => PartCategory.Exhaust;

        // Simplified estimates: the more of the system is replaced, the more the engine can breathe.
        public double PowerGainPercent => ExhaustType switch
        {
            ExhaustType.AxleBack => 2,
            ExhaustType.CatBack => 5,
            ExhaustType.FullSystem => 9,
            _ => 0
        };

        public double TorqueGainPercent => ExhaustType switch
        {
            ExhaustType.AxleBack => 1,
            ExhaustType.CatBack => 4,
            ExhaustType.FullSystem => 8,
            _ => 0
        };

        public override string Describe()
        {
            return $"Exhaust: {Name}, {ExhaustType}, +{PowerGainPercent}% power, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return ExhaustType switch
            {
                ExhaustType.AxleBack => 50,
                ExhaustType.CatBack => 70,
                ExhaustType.FullSystem => 85,
                _ => 30
            };
        }
    }
}
