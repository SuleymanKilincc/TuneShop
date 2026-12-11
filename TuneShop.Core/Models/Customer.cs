namespace TuneShop.Core.Models
{
    // The person who brings a car to the shop.
    public class Customer
    {
        private const int MinPhoneDigits = 10;

        public int Id { get; set; }

        private string _fullName = "";
        public required string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Customer name cannot be empty.", nameof(value));
                _fullName = value.Trim();
            }
        }

        private string _phone = "";
        public required string Phone
        {
            get => _phone;
            set
            {
                if (value == null || value.Count(char.IsDigit) < MinPhoneDigits)
                    throw new ArgumentException($"Phone number needs at least {MinPhoneDigits} digits.", nameof(value));
                _phone = value.Trim();
            }
        }

        // Optional, but when given it has to look like an address.
        private string? _email;
        public string? Email
        {
            get => _email;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    _email = null;
                    return;
                }

                if (!value.Contains('@'))
                    throw new ArgumentException("Email address must contain @.", nameof(value));
                _email = value.Trim();
            }
        }

        // Stored in UTC; screens convert to local time.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
