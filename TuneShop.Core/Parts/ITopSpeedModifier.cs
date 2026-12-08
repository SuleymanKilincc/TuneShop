namespace TuneShop.Core.Parts
{
    // Implemented by parts that change air drag. Negative means a lower top speed.
    public interface ITopSpeedModifier
    {
        double TopSpeedChangePercent { get; }
    }
}
