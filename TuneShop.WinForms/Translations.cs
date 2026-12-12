using System.Text.RegularExpressions;
using TuneShop.Core.Enums;

namespace TuneShop.WinForms;

// The calculation engine reports problems in English. These are the ones a person can run into
// while tuning a car, said in Turkish. Anything not listed here is shown as it came.
public static class Translations
{
    private static readonly (Regex Pattern, MatchEvaluator Say)[] Rules =
    {
        Rule(@"^(\d+) inch tires do not fit (\d+) inch wheels\.$",
            m => $"{m.Groups[1].Value} inç lastikler {m.Groups[2].Value} inç jantlara uymuyor."),
        Rule(@"^(\d+) mm brake discs do not fit inside (\d+) inch wheels\.$",
            m => $"{m.Groups[1].Value} mm fren diskleri {m.Groups[2].Value} inç jantların içine sığmıyor."),
        Rule(@"^([\d.,]+) bar of boost needs an intercooler\.$",
            m => $"{m.Groups[1].Value} bar basınç için intercooler gerekir."),
        Rule(@"^(\w+) needs a (\w+) on the car\.$",
            m => $"{Kind(m.Groups[1].Value)} takmak için araçta {Kind(m.Groups[2].Value)} olmalı."),
        Rule(@"^Remove the (\w+) first: it needs a (\w+)\.$",
            m => $"Önce {Kind(m.Groups[1].Value)} çıkarılmalı: {Kind(m.Groups[2].Value)} olmadan çalışmaz."),
        Rule(@"^Build already has a part of type (\w+)\.$",
            m => $"Bu araçta zaten bir {Kind(m.Groups[1].Value)} takılı."),
    };

    public static string Of(string message)
    {
        foreach ((Regex pattern, MatchEvaluator say) in Rules)
        {
            if (pattern.IsMatch(message))
                return pattern.Replace(message, say);
        }
        return message;
    }

    private static (Regex, MatchEvaluator) Rule(string pattern, MatchEvaluator say) => (new Regex(pattern), say);

    private static string Kind(string category) =>
        Enum.TryParse(category, out PartCategory parsed) ? Names.Of(parsed) : category;
}
