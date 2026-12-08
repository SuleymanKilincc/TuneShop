using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Suspension : Part, IHandlingModifier
    {
        private const int MaxDropMm = 80;

        public required SuspensionType SuspensionType { get; set; }

        // How far the car sits below factory ride height.
        private int _dropMm;
        public required int DropMm
        {
            get => _dropMm;
            set
            {
                if (value < 0 || value > MaxDropMm)
                    throw new ArgumentOutOfRangeException(nameof(value), $"Drop must be between 0 and {MaxDropMm} mm.");
                _dropMm = value;
            }
        }

        public override PartCategory Category => PartCategory.Suspension;

        // Simplified estimates of the extra cornering ability.
        public double HandlingGainPercent => SuspensionType switch
        {
            SuspensionType.LoweringSprings => 6,
            SuspensionType.Coilover => 15,
            _ => 0
        };

        public override string Describe()
        {
            return $"Suspension: {Name}, {SuspensionType}, {DropMm} mm lower, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            return SuspensionType switch
            {
                SuspensionType.LoweringSprings => 60,
                SuspensionType.Coilover => 85,
                _ => 30
            };
        }
    }
}
