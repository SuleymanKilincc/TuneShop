using TuneShop.Core.Enums;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Models
{
    public class Build
    {
        // Only upgrades are stored here; a slot without one keeps the factory part.
        // One slot per category, so two engines can never be installed at once.
        private readonly Dictionary<PartCategory, Part> _upgrades = new Dictionary<PartCategory, Part>();

        public IReadOnlyCollection<Part> Upgrades => _upgrades.Values;

        public Vehicle Vehicle { get; }

        public Build(Vehicle vehicle)
        {
            Vehicle = vehicle;
        }

        public void AddPart(Part part)
        {
            if (!_upgrades.TryAdd(part.Category, part))
                throw new InvalidOperationException($"Build already has a part of type {part.Category}.");
        }

        // What is on the car right now: the upgrade if there is one, otherwise the stock part.
        public Part? GetInstalledPart(PartCategory category)
        {
            return _upgrades.GetValueOrDefault(category) ?? Vehicle.GetStockPart(category);
        }

        public double GetTotalWeight()
        {
            // Vehicle.Weight already includes the stock parts, so a swap only adds the difference.
            double difference = Upgrades.Sum(p => p.Weight - (Vehicle.GetStockPart(p.Category)?.Weight ?? 0));
            return Vehicle.Weight + difference;
        }

        public decimal GetTotalPrice()
        {
            // Stock parts came with the car, so only upgrades cost money.
            decimal totalPrice = Upgrades.Sum(p => p.Price);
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
            if (_upgrades.Count == 0)
                return 0;

            return (int)Math.Round(Upgrades.Average(p => p.CalculateScore()));
        }

        // Removing an upgrade puts the stock part back.
        public void RemovePart(Part part)
        {
            // The slot must hold this exact part, not just any part of the same category.
            if (!_upgrades.TryGetValue(part.Category, out Part? installed) || installed != part)
                throw new InvalidOperationException("Build does not contain the specified part.");

            _upgrades.Remove(part.Category);
        }

        public void ReplacePart(Part part)
        {
            if (!_upgrades.ContainsKey(part.Category))
                throw new InvalidOperationException($"Build does not contain a part of type {part.Category}.");

            _upgrades[part.Category] = part;
        }

        private Engine? GetInstalledEngine()
        {
            return GetInstalledPart(PartCategory.Engine) as Engine;
        }
    }
}
