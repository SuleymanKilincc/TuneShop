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

        // Only the digits are kept, so "0555 123 45 67" and "05551234567" count as the same number.
        private string _phone = "";
        public required string Phone
        {
            get => _phone;
            set
            {
                string digits = new string((value ?? "").Where(char.IsDigit).ToArray());
                if (digits.Length < MinPhoneDigits)
                    throw new ArgumentException($"Phone number needs at least {MinPhoneDigits} digits.", nameof(value));
                _phone = digits;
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
