namespace TuneShop.Core.Parts
{
    // Implemented by parts that change how the car corners.
    public interface IHandlingModifier
    {
        double HandlingGainPercent { get; }
    }
}
