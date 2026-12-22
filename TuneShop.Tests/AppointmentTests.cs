using TuneShop.Core.Models;

namespace TuneShop.Tests
{
    public class AppointmentTests
    {
        private static Appointment At(int id, int car, int from, int to) => new Appointment
        {
            Id = id,
            CustomerVehicleId = car,
            Start = new DateTime(2026, 12, 28, from, 0, 0, DateTimeKind.Utc),
            End = new DateTime(2026, 12, 28, to, 0, 0, DateTimeKind.Utc)
        };

        [Fact]
        public void EnsureFits_EndBeforeStart_IsRefused()
        {
            var error = Assert.Throws<InvalidOperationException>(() => At(0, 1, 11, 10).EnsureFits(Array.Empty<Appointment>()));
            Assert.Equal("An appointment must end after it starts.", error.Message);
        }

        [Fact]
        public void EnsureFits_SecondLiftFree_IsAccepted()
        {
            At(0, 2, 10, 12).EnsureFits(new[] { At(1, 1, 9, 11) });
        }

        [Fact]
        public void EnsureFits_BothLiftsTaken_IsRefused()
        {
            var others = new[] { At(1, 1, 9, 12), At(2, 2, 11, 13) };

            var error = Assert.Throws<InvalidOperationException>(() => At(0, 3, 10, 14).EnsureFits(others));
            Assert.Equal("All lifts are taken at that time.", error.Message);
        }

        [Fact]
        public void EnsureFits_OthersOneAfterTheOther_LeaveTheSecondLiftFree()
        {
            At(0, 3, 9, 13).EnsureFits(new[] { At(1, 1, 9, 11), At(2, 2, 11, 13) });
        }

        [Fact]
        public void EnsureFits_SameCarTwice_IsRefused()
        {
            var error = Assert.Throws<InvalidOperationException>(() => At(0, 1, 10, 12).EnsureFits(new[] { At(1, 1, 11, 13) }));
            Assert.Equal("This car already has an appointment at that time.", error.Message);
        }

        [Fact]
        public void EnsureFits_MovingAnAppointment_DoesNotCountItself()
        {
            At(1, 1, 10, 12).EnsureFits(new[] { At(1, 1, 9, 11) });
        }
    }
}
