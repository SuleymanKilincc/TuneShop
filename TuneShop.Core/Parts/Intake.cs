using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Intake : Part, IPowerModifier
    {
        public required IntakeType IntakeType { get; set; }

        public override PartCategory Category => PartCategory.Intake;

        // Simplified estimates for each kind of intake.
        public double PowerGainPercent => IntakeType switch
        {
            IntakeType.PanelFilter => 2,
            IntakeType.ColdAir => 5,
            _ => 0
        };

        public double TorqueGainPercent => IntakeType switch
        {
            IntakeType.PanelFilter => 1,
            IntakeType.ColdAir => 4,
            _ => 0
        };

        public override string Describe()
        {
            return $"Intake: {Name}, {IntakeType}, +{PowerGainPercent}% power, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return IntakeType switch
            {
                IntakeType.PanelFilter => 50,
                IntakeType.ColdAir => 70,
                _ => 30
            };
        }
    }
}
