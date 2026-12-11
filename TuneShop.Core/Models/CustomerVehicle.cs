namespace TuneShop.Core.Models
{
    // One real car a customer owns: which catalog model it is, and its number plate.
    // Many customers can own the same model.
    public class CustomerVehicle
    {
        private const int MinPlateLength = 5;
        private const int MaxPlateLength = 10;

        public int Id { get; set; }

        public required int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public required int VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }

        // Kept in capitals without spaces, so "23 abc 123" and "23ABC123" are the same plate.
        private string _plate = "";
        public required string Plate
        {
            get => _plate;
            set
            {
                string plate = new string((value ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
                if (plate.Length < MinPlateLength || plate.Length > MaxPlateLength)
                    throw new ArgumentException($"Plate needs {MinPlateLength} to {MaxPlateLength} letters and digits.", nameof(value));
                _plate = plate;
            }
        }
    }
}
