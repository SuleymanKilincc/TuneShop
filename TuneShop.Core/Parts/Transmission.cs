using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    // The gearbox adds no engine power; it decides how quickly the next gear comes in.
    public class Transmission : Part
    {
        private const int MinGearCount = 4;
        private const int MaxGearCount = 10;

        public required TransmissionType TransmissionType { get; set; }

        private int _gearCount;
        public required int GearCount
        {
            get => _gearCount;
            set
            {
                if (value < MinGearCount || value > MaxGearCount)
                    throw new ArgumentOutOfRangeException(nameof(value), $"Gear count must be between {MinGearCount} and {MaxGearCount}.");
                _gearCount = value;
            }
        }

        public override PartCategory Category => PartCategory.Transmission;

        // Simplified estimate of one gear change.
        public int ShiftTimeMs => TransmissionType switch
        {
            TransmissionType.DualClutch => 100,
            TransmissionType.Automatic => 250,
            _ => 400
        };

        public override string Describe()
        {
            return $"Transmission: {Name}, {GearCount}-speed {TransmissionType}, {Price:C}, {Weight} kg";
        }

        public override int CalculateScore()
        {
            int typeScore = TransmissionType switch
            {
                TransmissionType.DualClutch => 80,
                TransmissionType.Automatic => 60,
                _ => 50
            };

            // Six gears is the reference; every extra gear is worth five points.
            return Math.Clamp(typeScore + (GearCount - 6) * 5, 0, 100);
        }
    }
}
