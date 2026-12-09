namespace TuneShop.Core.Dyno
{
    // One reading on the dyno: what the engine makes at a given speed.
    public record DynoPoint(int Rpm, double Horsepower, double Torque);
}
