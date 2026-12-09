using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public abstract class Part
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required decimal Price { get; set; }
        public required double Weight { get; set; }

        // Shop time needed to fit this part. It is charged on top of the part's own price.
        private decimal _laborHours;
        public decimal LaborHours
        {
            get => _laborHours;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Labor hours cannot be negative.");
                _laborHours = value;
            }
        }

        // The slot this part occupies on a car. A build holds one part per slot.
        public abstract PartCategory Category { get; }

        // Another slot that must be filled for this part to work; null when it stands alone.
        public virtual PartCategory? RequiredCategory => null;

        // Factory weight this part takes out of the car without filling a stock slot.
        public virtual double RemovedWeight => 0;

        public abstract string Describe();
        public abstract int CalculateScore();
    }
}