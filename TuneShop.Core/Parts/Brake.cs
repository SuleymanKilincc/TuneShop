using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts

{
    public class Brake : Part
    {
        public required int Diameter { get; set; }
        public required int PadThickness { get; set; }
        public required int RotorThickness { get; set; }
        public required BrakeType BrakeType { get; set; }

        public override PartCategory Category => PartCategory.Brake;

        // How hard these brakes can push the tires while slowing down, as a multiple of tire grip.
        // Better pads and bigger discs help: 0.0005 for every mm over 300, between -0.03 and +0.05.
        public double StoppingFactor
        {
            get
            {
                double pads = BrakeType switch
                {
                    BrakeType.Street => 1.10,
                    BrakeType.Sport => 1.15,
                    BrakeType.Race => 1.20,
                    _ => 1.05
                };
                double discBonus = Math.Clamp((Diameter - 300) * 0.0005, -0.03, 0.05);
                return Math.Round(pads + discBonus, 3);
            }
        }

        public override string Describe()
        {
            return $"Brake: {Name}, {Diameter} mm, pad thickness {PadThickness} mm, rotor thickness {RotorThickness} mm, {BrakeType}, {Price:C}, {Weight} kg";
        }

        
        public override int CalculateScore()
        {
            int typeBase = BrakeType switch
            {
                BrakeType.Street => 40,
                BrakeType.Sport => 60,
                BrakeType.Race => 80,
                _ => 0
            };
            int diameterBonus = Math.Clamp((Diameter - 280) / 6, 0, 20);
            int rotorBonus = Math.Clamp((RotorThickness - 20) / 2, 0, 10);
            return Math.Clamp(typeBase + diameterBonus + rotorBonus, 0, 100);
        }
    }
}
