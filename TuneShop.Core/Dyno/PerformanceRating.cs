using TuneShop.Core.Enums;

namespace TuneShop.Core.Dyno
{
    // One number (100-999) and the class it falls into, to compare cars at a glance.
    public record PerformanceRating(int Index, PerformanceClass Class);
}
