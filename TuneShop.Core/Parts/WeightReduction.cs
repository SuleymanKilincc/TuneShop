using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // Takes factory equipment out of the car. Weight is whatever goes back in,
    // such as lighter seats.
    public class WeightReduction : Part
    {
        public required WeightReductionLevel Level { get; set; }

        public override PartCategory Category => PartCategory.WeightReduction;

        // Simplified estimates: spare wheel and tools, then rear seats, then the whole interior.
        public override double RemovedWeight => Level switch
        {
            WeightReductionLevel.Street => 25,
            WeightReductionLevel.Sport => 60,
            WeightReductionLevel.Race => 120,
            _ => 0
        };

        public override string Describe()
        {
            return $"Weight reduction: {Name}, {Level}, -{RemovedWeight} kg, {Price:C}";
        }

        public override int CalculateScore()
        {
            return Level switch
            {
                WeightReductionLevel.Street => 55,
                WeightReductionLevel.Sport => 70,
                WeightReductionLevel.Race => 90,
                _ => 30
            };
        }
    }
}
