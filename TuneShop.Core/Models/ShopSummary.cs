namespace TuneShop.Core.Models
{
    public record StatusCount(WorkOrderStatus Status, int Count);

    public record PartCount(string Name, int Count);

    // The figures on the dashboard, worked out from the saved work orders.
    public class ShopSummary
    {
        public required int OrderCount { get; init; }

        // Money from finished jobs, from accepted ones still in the shop, and from offers not answered yet.
        public required decimal CompletedTotal { get; init; }
        public required decimal ApprovedTotal { get; init; }
        public required decimal QuoteTotal { get; init; }

        public required IReadOnlyList<StatusCount> ByStatus { get; init; }

        // The most ordered parts, the busiest first. Cancelled orders do not count.
        public required IReadOnlyList<PartCount> TopParts { get; init; }

        public static ShopSummary From(IEnumerable<WorkOrder> orders, int topParts = 5)
        {
            List<WorkOrder> all = orders.ToList();

            decimal Total(WorkOrderStatus status) => all.Where(o => o.Status == status).Sum(o => o.GrandTotal);

            return new ShopSummary
            {
                OrderCount = all.Count,
                CompletedTotal = Total(WorkOrderStatus.Completed),
                ApprovedTotal = Total(WorkOrderStatus.Approved),
                QuoteTotal = Total(WorkOrderStatus.Quote),
                ByStatus = all.GroupBy(o => o.Status)
                    .OrderBy(g => g.Key)
                    .Select(g => new StatusCount(g.Key, g.Count()))
                    .ToList(),
                TopParts = all.Where(o => o.Status != WorkOrderStatus.Cancelled)
                    .SelectMany(o => o.Lines)
                    .GroupBy(l => l.PartName)
                    .Select(g => new PartCount(g.Key, g.Count()))
                    .OrderByDescending(p => p.Count)
                    .ThenBy(p => p.Name, StringComparer.Ordinal)
                    .Take(topParts)
                    .ToList()
            };
        }
    }
}
