using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class CustomerTests
    {
        private static Customer Customer(string name = "Ada Yilmaz", string phone = "0555 123 45 67", string? email = null) =>
            new Customer { FullName = name, Phone = phone, Email = email };

        [Fact]
        public void Phone_KeepsOnlyDigits()
        {
            Assert.Equal("05551234567", Customer(phone: "0555 123-45 67").Phone);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void EmptyName_Throws(string name)
        {
            Assert.Throws<ArgumentException>(() => Customer(name: name));
        }

        [Fact]
        public void ShortPhone_Throws()
        {
            Assert.Throws<ArgumentException>(() => Customer(phone: "12345"));
        }

        [Fact]
        public void EmailWithoutAt_Throws()
        {
            Assert.Throws<ArgumentException>(() => Customer(email: "ada.example.com"));
        }

        [Fact]
        public void BlankEmail_IsStoredAsNull()
        {
            Assert.Null(Customer(email: "  ").Email);
        }
    }
}
