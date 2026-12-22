using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class ShopSummaryTests
    {
        private static WorkOrder Order(params (string Part, decimal Price)[] lines)
        {
            WorkOrder order = new WorkOrder { CustomerVehicleId = 1, HourlyRate = 100 };
            foreach ((string part, decimal price) in lines)
                order.Lines.Add(new WorkOrderLine { PartName = part, Price = price, LaborHours = 1 });
            return order;
        }

        [Fact]
        public void From_AddsUpMoneyByStatus()
        {
            WorkOrder done = Order(("Turbo", 3000));
            done.Approve();
            done.Complete();
            WorkOrder accepted = Order(("Egzoz", 1500));
            accepted.Approve();
            WorkOrder offered = Order(("Jant", 2000));

            ShopSummary summary = ShopSummary.From(new[] { done, accepted, offered });

            Assert.Equal(3, summary.OrderCount);
            Assert.Equal(3100m, summary.CompletedTotal);
            Assert.Equal(1600m, summary.ApprovedTotal);
            Assert.Equal(2100m, summary.QuoteTotal);
            Assert.Equal(3, summary.ByStatus.Count);
        }

        [Fact]
        public void From_RanksPartsAndLeavesOutCancelledOrders()
        {
            WorkOrder first = Order(("Turbo", 3000), ("Egzoz", 1500));
            WorkOrder second = Order(("Turbo", 3000));
            WorkOrder dropped = Order(("Jant", 2000), ("Jant", 2000), ("Jant", 2000));
            dropped.Cancel();

            ShopSummary summary = ShopSummary.From(new[] { first, second, dropped }, topParts: 1);

            PartCount top = Assert.Single(summary.TopParts);
            Assert.Equal(new PartCount("Turbo", 2), top);
        }

        [Fact]
        public void From_NoOrders_GivesZeros()
        {
            ShopSummary summary = ShopSummary.From(Array.Empty<WorkOrder>());

            Assert.Equal(0, summary.OrderCount);
            Assert.Equal(0m, summary.CompletedTotal);
            Assert.Empty(summary.ByStatus);
            Assert.Empty(summary.TopParts);
        }
    }
}
