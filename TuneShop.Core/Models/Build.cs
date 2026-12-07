using TuneShop.Core.Enums;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Models
{
    public class Build
    {
        // One slot per category, so two engines can never be installed at once.
        private readonly Dictionary<PartCategory, Part> _parts = new Dictionary<PartCategory, Part>();

        public IReadOnlyCollection<Part> Parts => _parts.Values;

        public Vehicle Vehicle { get; }

        public Build(Vehicle vehicle)
        {
            Vehicle = vehicle;
        }

        public void AddPart(Part part)
        {
            if (!_parts.TryAdd(part.Category, part))
                throw new InvalidOperationException($"Build already has a part of type {part.Category}.");
        }

        public double GetTotalWeight()
        {
            double totalWeight = Parts.Sum(p => p.Weight) + Vehicle.Weight;
            return totalWeight;
        }

        public decimal GetTotalPrice()
        {
            decimal totalPrice = Parts.Sum(p => p.Price);
            return totalPrice;
        }

        public int GetTotalHorsepower()
        {
            return GetInstalledEngine()?.Horsepower ?? Vehicle.Horsepower;
        }

        public int GetTotalTorque()
        {
            return GetInstalledEngine()?.Torque ?? Vehicle.Torque;
        }

        public int GetAveragePartScore()
        {
            if (_parts.Count == 0)
                return 0;

            return (int)Math.Round(Parts.Average(p => p.CalculateScore()));
        }

        public void RemovePart(Part part)
        {
            // The slot must hold this exact part, not just any part of the same category.
            if (!_parts.TryGetValue(part.Category, out Part? installed) || installed != part)
                throw new InvalidOperationException("Build does not contain the specified part.");

            _parts.Remove(part.Category);
        }

        public void ReplacePart(Part part)
        {
            if (!_parts.ContainsKey(part.Category))
                throw new InvalidOperationException($"Build does not contain a part of type {part.Category}.");

            _parts[part.Category] = part;
        }

        private Engine? GetInstalledEngine()
        {
            return _parts.GetValueOrDefault(PartCategory.Engine) as Engine;
        }
    }
}
