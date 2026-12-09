using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Tire : Part
    {
        public required int Width { get; set; }
        public required int AspectRatio { get; set; }
        public required int Diameter { get; set; }
        public required TireType TireType { get; set; }

        public override PartCategory Category => PartCategory.Tire;

        // Friction between tire and road (1.0 means it can pull as hard sideways as the car weighs).
        // Softer compounds grip more, and a wider tire adds a little: 0.001 per mm over 185 mm, at most 0.1.
        public double GripCoefficient
        {
            get
            {
                double compound = TireType switch
                {
                    TireType.Street => 0.85,
                    TireType.Sport => 1.0,
                    TireType.Race => 1.2,
                    _ => 0.8
                };
                double widthBonus = Math.Clamp((Width - 185) * 0.001, 0, 0.1);
                return Math.Round(compound + widthBonus, 3);
            }
        }

        public override string Describe()
        {
            return $"Tire: {Name}, {Width}/{AspectRatio}R{Diameter}, {TireType}, grip {GripCoefficient:0.00}, {Price:C}, {Weight} kg";
        }


        public override int CalculateScore()
        {
            int typeBase = TireType switch
            {
                TireType.Street => 40,
                TireType.Sport => 60,
                TireType.Race => 80,
                _ => 0
            };
            int profileBonus = Math.Clamp((60 - AspectRatio) / 3, 0, 10);
            int widthBonus = Math.Clamp((Width - 185) / 5, 0, 20);
            return Math.Clamp(typeBase + widthBonus + profileBonus, 0, 100);
        }
    }
}