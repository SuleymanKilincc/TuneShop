using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public abstract class Part
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required decimal Price { get; set; }
        public required double Weight { get; set; }

        // The slot this part occupies on a car. A build holds one part per slot.
        public abstract PartCategory Category { get; }

        public abstract string Describe();
        public abstract int CalculateScore();
    }
}