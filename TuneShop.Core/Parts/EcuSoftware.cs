using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // A new map for the engine control unit. Nothing is bolted on, so it weighs nothing.
    public class EcuSoftware : Part, IPowerModifier
    {
        public required EcuStage Stage { get; set; }

        public override PartCategory Category => PartCategory.EcuSoftware;

        // Simplified estimates for each tuning stage.
        public double PowerGainPercent => Stage switch
        {
            EcuStage.Stage1 => 10,
            EcuStage.Stage2 => 18,
            _ => 0
        };

        public double TorqueGainPercent => Stage switch
        {
            EcuStage.Stage1 => 12,
            EcuStage.Stage2 => 22,
            _ => 0
        };

        public override string Describe()
        {
            return $"ECU software: {Name}, {Stage}, +{PowerGainPercent}% power, {Price:C}";
        }

        public override int CalculateScore()
        {
            return Stage switch
            {
                EcuStage.Stage1 => 65,
                EcuStage.Stage2 => 85,
                _ => 30
            };
        }
    }
}
