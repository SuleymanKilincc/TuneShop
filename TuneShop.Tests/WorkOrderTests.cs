using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class WorkOrderTests
    {
        private static CustomerVehicle Owned() =>
            new CustomerVehicle { Id = 7, CustomerId = 1, VehicleId = 1, Plate = "34 ABC 123" };

        private static Build WithTurboAndIntercooler()
        {
            Build build = new Build(TestData.Car());
            build.AddPart(TestData.Turbo());
            build.AddPart(TestData.Intercooler());
            return build;
        }

        [Fact]
        public void From_CopiesEveryUpgradeAsALine()
        {
            WorkOrder order = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);

            Assert.Equal(2, order.Lines.Count);
            Assert.Equal(7, order.CustomerVehicleId);
            Assert.Contains(order.Lines, l => l.Category == PartCategory.Turbo && l.Price == 2500);
        }

        [Fact]
        public void Totals_AddPartsAndLabor()
        {
            // 2500 + 900 for parts; (12 + 5.5) hours at 500 for labor.
            WorkOrder order = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);

            Assert.Equal(3400m, order.PartsTotal);
            Assert.Equal(8750m, order.LaborTotal);
            Assert.Equal(12150m, order.GrandTotal);
        }

        [Fact]
        public void Totals_MatchTheBuild()
        {
            Build build = WithTurboAndIntercooler();
            WorkOrder order = WorkOrder.From(Owned(), build, 500);

            Assert.Equal(build.GetGrandTotal(500), order.GrandTotal);
        }

        [Fact]
        public void From_RefusesABuildWithoutUpgrades()
        {
            Assert.Throws<InvalidOperationException>(() => WorkOrder.From(Owned(), new Build(TestData.Car()), 500));
        }

        [Fact]
        public void LinesKeepTheirPriceWhenThePartChangesLater()
        {
            Build build = WithTurboAndIntercooler();
            WorkOrder order = WorkOrder.From(Owned(), build, 500);

            build.Upgrades.First(p => p.Category == PartCategory.Turbo).Price = 9999;

            Assert.Equal(3400m, order.PartsTotal);
        }

        [Fact]
        public void HourlyRate_CannotBeNegative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WorkOrder.From(Owned(), WithTurboAndIntercooler(), -1));
        }

        [Fact]
        public void Status_FollowsQuoteApprovedCompleted()
        {
            WorkOrder order = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);
            Assert.Equal(WorkOrderStatus.Quote, order.Status);

            order.Approve();
            Assert.Equal(WorkOrderStatus.Approved, order.Status);

            order.Complete();
            Assert.Equal(WorkOrderStatus.Completed, order.Status);
        }

        [Fact]
        public void Complete_NeedsApprovalFirst()
        {
            WorkOrder order = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);

            Assert.Throws<InvalidOperationException>(() => order.Complete());
        }

        [Fact]
        public void Cancel_WorksUntilTheJobIsFinished()
        {
            WorkOrder quote = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);
            quote.Cancel();
            Assert.Equal(WorkOrderStatus.Cancelled, quote.Status);

            WorkOrder done = WorkOrder.From(Owned(), WithTurboAndIntercooler(), 500);
            done.Approve();
            done.Complete();
            Assert.Throws<InvalidOperationException>(() => done.Cancel());
        }
    }
}
