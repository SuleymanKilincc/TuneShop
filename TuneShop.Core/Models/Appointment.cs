namespace TuneShop.Core.Models
{
    // A time a customer's car is expected in the shop.
    public class Appointment
    {
        // The shop has this many lifts, so this many cars can be worked on at the same time.
        public const int Lifts = 2;

        public int Id { get; set; }

        public required int CustomerVehicleId { get; set; }
        public CustomerVehicle? CustomerVehicle { get; set; }

        // Both stored in UTC; screens convert to local time.
        public required DateTime Start { get; set; }
        public required DateTime End { get; set; }

        private string _note = "";
        public string Note
        {
            get => _note;
            set => _note = (value ?? "").Trim();
        }

        private bool Overlaps(DateTime start, DateTime end) => Start < end && End > start;

        // Says no when this time cannot be booked next to the others. Back to back is fine.
        public void EnsureFits(IEnumerable<Appointment> others)
        {
            if (End <= Start)
                throw new InvalidOperationException("An appointment must end after it starts.");

            List<Appointment> near = others.Where(o => (Id == 0 || o.Id != Id) && o.Overlaps(Start, End)).ToList();
            if (near.Any(o => o.CustomerVehicleId == CustomerVehicleId))
                throw new InvalidOperationException("This car already has an appointment at that time.");

            // The busiest moment inside this appointment is where it starts or where another one starts.
            IEnumerable<DateTime> moments = near.Select(o => o.Start).Where(s => s > Start).Append(Start);
            if (moments.Any(m => near.Count(o => o.Start <= m && o.End > m) >= Lifts))
                throw new InvalidOperationException("All lifts are taken at that time.");
        }
    }
}
