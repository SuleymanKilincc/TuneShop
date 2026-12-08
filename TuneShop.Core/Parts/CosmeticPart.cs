namespace TuneShop.Core.Parts
{
    // Changes how the car looks, not how it drives.
    public abstract class CosmeticPart : Part
    {
        // Sealed: no cosmetic part may claim a performance score.
        public sealed override int CalculateScore()
        {
            return 0;
        }
    }
}
