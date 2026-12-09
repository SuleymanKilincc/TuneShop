using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.Core.Parts
{
    // A new map for the engine control unit. Nothing is bolted on, so it weighs nothing.
    public class EcuSoftware : Part, IBuildAwarePowerModifier
    {
        public required EcuStage Stage { get; set; }

        public override PartCategory Category => PartCategory.EcuSoftware;

        // Simplified estimates for each tuning stage. A naturally aspirated engine can only be
        // tuned a little (timing, fuel); a turbo engine can also get more boost from the map.
        // The plain properties are the naturally aspirated baseline.
        public double PowerGainPercent => Stage switch
        {
            EcuStage.Stage1 => 5,
            EcuStage.Stage2 => 9,
            _ => 0
        };

        public double TorqueGainPercent => Stage switch
        {
            EcuStage.Stage1 => 6,
            EcuStage.Stage2 => 11,
            _ => 0
        };

        public double GetPowerGainPercent(Build build)
        {
            if (!build.HasTurbo())
                return PowerGainPercent;

            return Stage switch
            {
                EcuStage.Stage1 => 15,
                EcuStage.Stage2 => 27,
                _ => 0
            };
        }

        public double GetTorqueGainPercent(Build build)
        {
            if (!build.HasTurbo())
                return TorqueGainPercent;

            return Stage switch
            {
                EcuStage.Stage1 => 18,
                EcuStage.Stage2 => 33,
                _ => 0
            };
        }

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
