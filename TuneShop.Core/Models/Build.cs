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
            EnsureRequirementIsMet(part);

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
            double difference = Upgrades.Sum(p => p.Weight - (Vehicle.GetStockPart(p.Category)?.Weight ?? 0) - p.RemovedWeight);
            return Vehicle.Weight + difference;
        }

        public decimal GetTotalPrice()
        {
            // Stock parts came with the car, so only upgrades cost money.
            decimal totalPrice = Upgrades.Sum(p => p.Price);
            return totalPrice;
        }

        public decimal GetTotalLaborHours()
        {
            // Only upgrades need fitting; the stock parts were fitted at the factory.
            return Upgrades.Sum(p => p.LaborHours);
        }

        public decimal GetTotalLaborCost(decimal hourlyRate)
        {
            if (hourlyRate < 0)
                throw new ArgumentOutOfRangeException(nameof(hourlyRate), "Hourly rate cannot be negative.");

            return GetTotalLaborHours() * hourlyRate;
        }

        // What the customer pays: the parts plus the work to fit them.
        public decimal GetGrandTotal(decimal hourlyRate)
        {
            return GetTotalPrice() + GetTotalLaborCost(hourlyRate);
        }

        // A turbo from the factory counts too, so ask for what is on the car, not only the upgrades.
        public bool HasTurbo()
        {
            return GetInstalledPart(PartCategory.Turbo) != null;
        }

        public int GetTotalHorsepower()
        {
            int engineHorsepower = GetInstalledEngine()?.Horsepower ?? Vehicle.Horsepower;
            double gain = GetGainPercent<IPowerModifier>(m => m is IBuildAwarePowerModifier aware ? aware.GetPowerGainPercent(this) : m.PowerGainPercent);
            return (int)Math.Round(engineHorsepower * (1 + gain / 100));
        }

        public int GetTotalTorque()
        {
            int engineTorque = GetInstalledEngine()?.Torque ?? Vehicle.Torque;
            double gain = GetGainPercent<IPowerModifier>(m => m is IBuildAwarePowerModifier aware ? aware.GetTorqueGainPercent(this) : m.TorqueGainPercent);
            return (int)Math.Round(engineTorque * (1 + gain / 100));
        }

        // Cornering ability gained over the factory car.
        public double GetHandlingGainPercent()
        {
            return GetGainPercent<IHandlingModifier>(m => m.HandlingGainPercent);
        }

        // Cornering grip in g: what the tires hold, improved by everything that helps handling.
        public double GetGrip()
        {
            return Math.Round(GetTireGrip() * (1 + GetHandlingGainPercent() / 100), 2);
        }

        // What the tires alone hold; this is what limits pulling away from a standstill.
        public double GetTireGrip()
        {
            const double NoTireGrip = 0.8;
            return (GetInstalledPart(PartCategory.Tire) as Tire)?.GripCoefficient ?? NoTireGrip;
        }

        // Top speed compared with the factory car; negative when drag has been added.
        public double GetTopSpeedChangePercent()
        {
            return GetGainPercent<ITopSpeedModifier>(m => m.TopSpeedChangePercent);
        }

        public int GetAveragePartScore()
        {
            // Cosmetic parts say nothing about performance, so they stay out of the average.
            List<Part> performanceParts = Upgrades.Where(p => p is not CosmeticPart).ToList();
            if (performanceParts.Count == 0)
                return 0;

            return (int)Math.Round(performanceParts.Average(p => p.CalculateScore()));
        }

        // Checked on the build as a whole instead of inside AddPart: wheels and tires are
        // often changed together, so one of them has to be allowed on first.
        public IReadOnlyList<string> GetProblems()
        {
            List<string> problems = new List<string>();

            if (GetInstalledPart(PartCategory.Wheel) is Wheel wheel
                && GetInstalledPart(PartCategory.Tire) is Tire tire
                && wheel.Diameter != tire.Diameter)
            {
                problems.Add($"{tire.Diameter} inch tires do not fit {wheel.Diameter} inch wheels.");
            }

            AddBrakeFitProblem(problems);
            AddBoostProblem(problems);

            return problems;
        }

        // The disc sits inside the rim, and the caliper around it needs room too.
        private void AddBrakeFitProblem(List<string> problems)
        {
            const double MmPerInch = 25.4;
            const double CaliperClearanceMm = 60;

            // Without a separate wheel part, the tire tells the rim size.
            int? rim = (GetInstalledPart(PartCategory.Wheel) as Wheel)?.Diameter
                ?? (GetInstalledPart(PartCategory.Tire) as Tire)?.Diameter;

            if (GetInstalledPart(PartCategory.Brake) is Brake brake
                && rim is int inches
                && brake.Diameter > inches * MmPerInch - CaliperClearanceMm)
            {
                problems.Add($"{brake.Diameter} mm brake discs do not fit inside {inches} inch wheels.");
            }
        }

        // Compressing air heats it up; above this boost the engine needs it cooled first.
        private void AddBoostProblem(List<string> problems)
        {
            const double MaxBoostWithoutIntercoolerBar = 1.0;

            if (GetInstalledPart(PartCategory.Turbo) is Turbo turbo
                && turbo.BoostBar > MaxBoostWithoutIntercoolerBar
                && GetInstalledPart(PartCategory.Intercooler) == null)
            {
                problems.Add($"{turbo.BoostBar} bar of boost needs an intercooler.");
            }
        }

        // Removing an upgrade puts the stock part back.
        public void RemovePart(Part part)
        {
            // The slot must hold this exact part, not just any part of the same category.
            if (!_upgrades.TryGetValue(part.Category, out Part? installed) || installed != part)
                throw new InvalidOperationException("Build does not contain the specified part.");

            // Without a stock part to fall back on, nothing that depends on this slot may stay.
            Part? dependent = Upgrades.FirstOrDefault(p => p.RequiredCategory == part.Category);
            if (dependent != null && Vehicle.GetStockPart(part.Category) == null)
                throw new InvalidOperationException($"Remove the {dependent.Category} first: it needs a {part.Category}.");

            _upgrades.Remove(part.Category);
        }

        public void ReplacePart(Part part)
        {
            if (!_upgrades.ContainsKey(part.Category))
                throw new InvalidOperationException($"Build does not contain a part of type {part.Category}.");

            EnsureRequirementIsMet(part);
            _upgrades[part.Category] = part;
        }

        private void EnsureRequirementIsMet(Part part)
        {
            if (part.RequiredCategory is PartCategory required && GetInstalledPart(required) == null)
                throw new InvalidOperationException($"{part.Category} needs a {required} on the car.");
        }

        // Factory figures already include the stock parts, so only the difference to them counts.
        private double GetGainPercent<TModifier>(Func<TModifier, double> gainOf) where TModifier : class
        {
            return Upgrades.Sum(p =>
            {
                double upgrade = p is TModifier added ? gainOf(added) : 0;
                double stock = Vehicle.GetStockPart(p.Category) is TModifier removed ? gainOf(removed) : 0;
                return upgrade - stock;
            });
        }

        private Engine? GetInstalledEngine()
        {
            return GetInstalledPart(PartCategory.Engine) as Engine;
        }
    }
}
