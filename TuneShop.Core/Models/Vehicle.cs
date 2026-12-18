using TuneShop.Core.Enums;
using TuneShop.Core.Parts;

namespace TuneShop.Core.Models
{
    public class Vehicle
    {
        // The parts the car left the factory with. Weight already includes them.
        private readonly Dictionary<PartCategory, Part> _stockParts = new Dictionary<PartCategory, Part>();

        public int Id { get; set; }
        public string Model { get; set; }
        public int Horsepower { get; set; }
        public int Torque { get; set; }
        public VehicleType Type { get; set; }
        public int Year { get; set; }

        // Most tuning cars are rear-wheel drive, so that is what a car is unless it says otherwise.
        public Drivetrain Drivetrain { get; set; } = Drivetrain.Rwd;

        private double _weight;
        public double Weight
        {
            get => _weight;
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Weight must be positive.", nameof(value));
                _weight = value;
            }
        }

        // Typical family car values; a vehicle with known figures sets its own.
        private double _dragCoefficient = 0.32;
        public double DragCoefficient
        {
            get => _dragCoefficient;
            set
            {
                if (value <= 0 || value > 1.5)
                    throw new ArgumentOutOfRangeException(nameof(value), "Drag coefficient must be above 0 and at most 1.5.");
                _dragCoefficient = value;
            }
        }

        private double _frontalAreaM2 = 2.2;
        public double FrontalAreaM2
        {
            get => _frontalAreaM2;
            set
            {
                if (value <= 0 || value > 10)
                    throw new ArgumentOutOfRangeException(nameof(value), "Frontal area must be above 0 and at most 10 square meters.");
                _frontalAreaM2 = value;
            }
        }

        public Vehicle(string model, int horsepower, int torque, double weight, VehicleType type, int year)
        {
            Model = model;
            Horsepower = horsepower;
            Torque = torque;
            Weight = weight;
            Type = type;
            Year = year;
        }

        public void AddStockPart(Part part)
        {
            if (!_stockParts.TryAdd(part.Category, part))
                throw new InvalidOperationException($"Vehicle already has a stock part of type {part.Category}.");
        }

        // Everything the car left the factory with.
        public IReadOnlyCollection<Part> StockParts => _stockParts.Values;

        public Part? GetStockPart(PartCategory category)
        {
            return _stockParts.GetValueOrDefault(category);
        }

        public string Describe()
        {
            return $"{Model} ({Year}): {Horsepower} hp, {Torque} Nm, {Weight} kg, {Type}";
        }

        public int CalculateScore()
        {
            int typeBase = Type switch
            {
                VehicleType.Street => 10,
                VehicleType.Sport => 40,
                VehicleType.Race => 70,
                _ => 0
            };

            double powerToWeight = (Horsepower + Torque) / Weight;
            int ratioScore = (int)Math.Min(powerToWeight * 40, 30);

            return typeBase + ratioScore;
        }
    }
}