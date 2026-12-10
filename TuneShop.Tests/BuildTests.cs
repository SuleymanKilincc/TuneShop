using TuneShop.Core.Enums;
using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class BuildTests
    {
        [Fact]
        public void AddPart_AddsWeightAndPrice()
        {
            Build build = new Build(TestData.Car());

            build.AddPart(TestData.Turbo());

            Assert.Equal(1275, build.GetTotalWeight());
            Assert.Equal(2500, build.GetTotalPrice());
        }

        [Fact]
        public void AddPart_SecondPartOfSameCategory_Throws()
        {
            Build build = new Build(TestData.Car());
            build.AddPart(TestData.Turbo());

            Assert.Throws<InvalidOperationException>(() => build.AddPart(TestData.Turbo()));
        }

        [Fact]
        public void AddPart_IntercoolerWithoutTurbo_Throws()
        {
            Build build = new Build(TestData.Car());

            Assert.Throws<InvalidOperationException>(() => build.AddPart(TestData.Intercooler()));
        }

        [Fact]
        public void GrandTotal_IsPartsPlusLabor()
        {
            Build build = new Build(TestData.Car());
            build.AddPart(TestData.Turbo());
            build.AddPart(TestData.Intercooler());

            Assert.Equal(17.5m, build.GetTotalLaborHours());
            Assert.Equal(700m, build.GetTotalLaborCost(40));
            Assert.Equal(4100m, build.GetGrandTotal(40));
        }

        [Fact]
        public void EcuSoftware_GainsMoreWithTurbo()
        {
            Build build = new Build(TestData.Car());
            build.AddPart(TestData.Ecu(EcuStage.Stage1));
            Assert.Equal(210, build.GetTotalHorsepower());

            build.AddPart(TestData.Turbo());

            Assert.Equal(310, build.GetTotalHorsepower());
        }

        [Fact]
        public void Turbo_BoostOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TestData.Turbo(boostBar: 5));
        }

        [Theory]
        [InlineData(0.8, 0)]
        [InlineData(1.4, 1)]
        public void GetProblems_HighBoostNeedsIntercooler(double boostBar, int expectedProblems)
        {
            Build build = new Build(TestData.Car());

            build.AddPart(TestData.Turbo(boostBar));

            Assert.Equal(expectedProblems, build.GetProblems().Count);
        }

        [Theory]
        [InlineData(350, 0)]
        [InlineData(380, 1)]
        public void GetProblems_BrakeDiscMustFitInsideWheel(int discMm, int expectedProblems)
        {
            Build build = new Build(TestData.Car());

            build.AddPart(TestData.Brake(discMm));

            Assert.Equal(expectedProblems, build.GetProblems().Count);
        }
    }
}
