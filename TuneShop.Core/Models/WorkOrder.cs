using TuneShop.Core.Enums;

namespace TuneShop.Core.Models
{
    // Where a work order is in its life: offered, accepted by the customer, finished, or dropped.
    public enum WorkOrderStatus
    {
        Quote,
        Approved,
        Completed,
        Cancelled
    }

    // The paper behind one job: which car, which parts go on it and what the customer pays.
    // Prices are copied onto the lines when the order is made, so changing the catalog
    // later never changes what an old customer was quoted.
    public class WorkOrder
    {
        public int Id { get; set; }

        public required int CustomerVehicleId { get; set; }
        public CustomerVehicle? CustomerVehicle { get; set; }

        // Stored in UTC; screens convert to local time.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        private decimal _hourlyRate;
        public required decimal HourlyRate
        {
            get => _hourlyRate;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Hourly rate cannot be negative.");
                _hourlyRate = value;
            }
        }

        public WorkOrderStatus Status { get; private set; } = WorkOrderStatus.Quote;

        public List<WorkOrderLine> Lines { get; set; } = new List<WorkOrderLine>();

        public decimal PartsTotal => Lines.Sum(l => l.Price);
        public decimal LaborHours => Lines.Sum(l => l.LaborHours);
        public decimal LaborTotal => LaborHours * HourlyRate;
        public decimal GrandTotal => PartsTotal + LaborTotal;

        // Writes down the upgrades of a build as they are priced today.
        public static WorkOrder From(CustomerVehicle car, Build build, decimal hourlyRate)
        {
            if (build.Upgrades.Count == 0)
                throw new InvalidOperationException("There is nothing to quote: the build has no upgrades.");

            WorkOrder order = new WorkOrder { CustomerVehicleId = car.Id, CustomerVehicle = car, HourlyRate = hourlyRate };
            foreach (var part in build.Upgrades.OrderBy(p => p.Category))
            {
                order.Lines.Add(new WorkOrderLine
                {
                    PartId = part.Id == 0 ? null : part.Id,
                    Category = part.Category,
                    PartName = part.Name,
                    Price = part.Price,
                    LaborHours = part.LaborHours
                });
            }

            return order;
        }

        // The customer said yes.
        public void Approve()
        {
            if (Status != WorkOrderStatus.Quote)
                throw new InvalidOperationException("Only a quote can be approved.");
            Status = WorkOrderStatus.Approved;
        }

        // The work is done and the car goes back.
        public void Complete()
        {
            if (Status != WorkOrderStatus.Approved)
                throw new InvalidOperationException("Only an approved order can be completed.");
            Status = WorkOrderStatus.Completed;
        }

        // A finished job cannot be taken back.
        public void Cancel()
        {
            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                throw new InvalidOperationException("A completed or cancelled order cannot be cancelled.");
            Status = WorkOrderStatus.Cancelled;
        }
    }

    // One part on a work order, with the price and fitting time it had when the order was made.
    public class WorkOrderLine
    {
        public int Id { get; set; }
        public int WorkOrderId { get; set; }

        // Empty when the part was later removed from the catalog; the name below still says what it was.
        public int? PartId { get; set; }

        public PartCategory Category { get; set; }
        public required string PartName { get; set; }
        public decimal Price { get; set; }
        public decimal LaborHours { get; set; }
    }
}
