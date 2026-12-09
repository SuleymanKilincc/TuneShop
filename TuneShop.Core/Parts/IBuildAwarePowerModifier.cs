using TuneShop.Core.Models;

namespace TuneShop.Core.Parts
{
    // For parts whose gain depends on what else is on the car, such as an ECU map
    // that gains much more when a turbo is there to push harder.
    // The plain IPowerModifier values are the baseline used when no build is known.
    public interface IBuildAwarePowerModifier : IPowerModifier
    {
        double GetPowerGainPercent(Build build);
        double GetTorqueGainPercent(Build build);
    }
}
