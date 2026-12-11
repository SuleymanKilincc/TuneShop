using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class CustomerVehicleTests
    {
        private static CustomerVehicle Car(string plate) =>
            new CustomerVehicle { CustomerId = 1, VehicleId = 1, Plate = plate };

        [Fact]
        public void Plate_IsStoredInCapitalsWithoutSpaces()
        {
            Assert.Equal("23ABC123", Car("23 abc 123").Plate);
        }

        [Theory]
        [InlineData("")]
        [InlineData("23A")]
        [InlineData("23ABCDEF1234")]
        public void Plate_WrongLength_Throws(string plate)
        {
            Assert.Throws<ArgumentException>(() => Car(plate));
        }
    }
}
