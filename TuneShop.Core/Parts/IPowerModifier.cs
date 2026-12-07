namespace TuneShop.Core.Parts
{
    // Implemented by parts that change what the engine produces.
    public interface IPowerModifier
    {
        double PowerGainPercent { get; }
        double TorqueGainPercent { get; }
    }
}
