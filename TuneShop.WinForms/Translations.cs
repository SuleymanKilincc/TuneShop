using System.Text.RegularExpressions;
using TuneShop.Core.Enums;

namespace TuneShop.WinForms;

// The calculation engine reports problems in English. These are the ones a person can run into
// while tuning a car or filling in a form, said in Turkish. Anything not listed here is shown as it came.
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
        Rule(@"^Build does not contain a part of type (\w+)\.$",
            m => $"Araçta takılı bir {Kind(m.Groups[1].Value)} yok."),
        Rule(@"^Build does not contain the specified part\.$", _ => "Bu parça araçta takılı değil."),
        Rule(@"^Vehicle already has a stock part of type (\w+)\.$",
            m => $"Bu araçta zaten bir fabrika {Kind(m.Groups[1].Value)} tanımlı."),

        // What the part and customer classes refuse when a form hands them a wrong value.
        Rule(@"^Labor hours cannot be negative\.$", _ => "İşçilik saati negatif olamaz."),
        Rule(@"^Hourly rate cannot be negative\.$", _ => "Saatlik ücret negatif olamaz."),
        Rule(@"^Weight must be positive\.$", _ => "Ağırlık sıfırdan büyük olmalı."),
        Rule(@"^Wheel diameter must be between (\d+) and (\d+) inches\.$",
            m => $"Jant çapı {m.Groups[1].Value} ile {m.Groups[2].Value} inç arasında olmalı."),
        Rule(@"^Boost must be above 0 and at most ([\d.,]+) bar\.$",
            m => $"Basınç 0'dan büyük ve en fazla {m.Groups[1].Value} bar olmalı."),
        Rule(@"^Temperature drop must be above 0 and at most ([\d.,]+) °C\.$",
            m => $"Sıcaklık düşüşü 0'dan büyük ve en fazla {m.Groups[1].Value} °C olmalı."),
        Rule(@"^Drop must be between 0 and (\d+) mm\.$",
            m => $"Alçaltma 0 ile {m.Groups[1].Value} mm arasında olmalı."),
        Rule(@"^Gear count must be between (\d+) and (\d+)\.$",
            m => $"Vites sayısı {m.Groups[1].Value} ile {m.Groups[2].Value} arasında olmalı."),
        Rule(@"^Paint needs a color\.$", _ => "Boyanın bir rengi olmalı."),
        Rule(@"^Drag coefficient must be above 0 and at most ([\d.,]+)\.$",
            m => $"Sürtünme katsayısı 0'dan büyük ve en fazla {m.Groups[1].Value} olmalı."),
        Rule(@"^Frontal area must be above 0 and at most (\d+) square meters\.$",
            m => $"Ön alan 0'dan büyük ve en fazla {m.Groups[1].Value} m² olmalı."),
        Rule(@"^Customer name cannot be empty\.$", _ => "Ad soyad boş olamaz."),
        Rule(@"^Email address must contain @\.$", _ => "E-posta adresi '@' içermeli."),
        Rule(@"^Phone number needs at least (\d+) digits\.$",
            m => $"Telefon numarası en az {m.Groups[1].Value} rakam olmalı."),
        Rule(@"^Plate needs (\d+) to (\d+) letters and digits\.$",
            m => $"Plaka {m.Groups[1].Value} ile {m.Groups[2].Value} harf veya rakam içermeli."),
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
