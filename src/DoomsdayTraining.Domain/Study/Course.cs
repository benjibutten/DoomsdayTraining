using DoomsdayTraining.Domain.Models;
using DoomsdayTraining.Domain.Services;

namespace DoomsdayTraining.Domain.Study;

public record Lesson(Topic Topic, string Title, string Introduction, string Reading, Question[] Questions);

public record Question(
    string Id, string Prompt, string Context, string Hint, string Explanation,
    int Answer, int[] Options, bool IsWeekday = false, DateOnly? Date = null, Func<Question>? Variation = null)
{
    /// <summary>
    /// Returns the same exercise with new numbers. The <see cref="Id"/> is kept so that progress carries over.
    /// Questions about fixed facts return themselves.
    /// </summary>
    public Question Fresh() => Variation is null ? this : Variation() with { Id = Id };

    public string Label(int value) => IsWeekday ? ((Weekday)value).ToString() : value.ToString();
}

public static class Course
{
    private static readonly int[] Weekdays = [0, 1, 2, 3, 4, 5, 6];
    private const string Months = "learn/month-doomsdays";
    private const string Years = "learn/year-doomsday";

    public static readonly Lesson[] Lessons =
    [
        new(Topic.Counting, "Räkna dagar", "Utgå från en dag du känner till. Flytta ett steg för varje dag framåt eller bakåt.", "learn/final-step",
            [Count(new(2024, 4, 6)), Count(new(2025, 6, 5)), Count(new(2026, 8, 15)), Count(new(2023, 10, 19)), Count(new(2024, 12, 4))]),
        new(Topic.EvenMonths, "Jämna månader", "4 april, 6 juni, 8 augusti, 10 oktober och 12 december infaller på samma veckodag inom ett år. Den kallas årets Doomsday.", Months,
            [Month(4), Month(8), Month(12), Month(6), Month(10)]),
        new(Topic.OddMonths, "Udda månader", "Minns ”9 till 5 på 7-Eleven”. Byt plats på dag och månad i varje par. 9 maj blir 5 september och 7 november blir 11 juli.", Months,
            [Month(5), Month(11), Month(9), Month(7)]),
        new(Topic.Winter, "Januari till mars", "Börja på 3 januari och sista februari. Vid skottår blir det 4 januari och 29 februari. En vecka efter sista februari är det alltid 7 mars.", Months,
            [Month(1), Month(2, true), Month(3), Month(1, true), Month(2)]),
        new(Topic.ThisYear, "Datum i år", $"Doomsday {ThisYear} är en {Lower(YearDoomsdayCalculator.Calculate(ThisYear))}. Den gäller hela året, så lär dig den utantill. Hitta ett känt datum i månaden och räkna därifrån.", Months,
            [DoomsdayNow(), Now(12, 24), Now(5, 17), Now(9, 3), Now(2, 14)]),
        new(Topic.Century, "Sekelankare", "Börja med veckodagen för seklets första år. Minns FrOTS från 1800 och framåt – fredag, onsdag, tisdag, söndag.", "learn/century-anchor",
            [Century(2026), Century(1987), Century(2150), Century(1842)]),
        new(Topic.Parts, "Tolvor och rester", "Ta årets två sista siffror. Räkna hela tolvor, det som blir över och hela fyror i resten. De tre talen ger antalet steg från sekelankaret.", Years,
            [Split(2029, 0), Split(2029, 1), Split(2029, 2), Split(1987, 1), Split(1958, 2)]),
        new(Topic.Year, "Årets Doomsday", "Lägg tolvor, rest och extra skottdagar till sekelankaret. Stryk hela veckor. Söndag har nummer 0, måndag 1 och så vidare till lördag 6.", Years,
            [Year(2024), Year(2029), Year(1987), Year(1958), Year(2119)]),
        new(Topic.FullDate, "Hela datum", "Hitta sekelankaret och räkna ut årets Doomsday. Välj ett känt datum i månaden och räkna därifrån.", "learn/overview",
            [Full(new(2024, 6, 8)), Full(new(1987, 3, 23)), Full(new(2000, 2, 27)), Full(new(1900, 1, 16)), Full(new(1867, 7, 10))])
    ];

    private static int ThisYear => DateTime.Today.Year;

    public static Lesson For(Topic topic) => Lessons.Single(lesson => lesson.Topic == topic);

    private static Question Count(DateOnly date)
    {
        var result = DoomsdayAlgorithm.Calculate(date);
        return new($"count-{date:yyyyMMdd}", $"Vilken veckodag är {DayMonth(date)}?",
            $"Den {DayMonth(result.MonthDoomsdayDate)} {date.Year} är en {Lower(result.YearDoomsday)}.",
            CountingHint(result), CountExplanation(result), (int)result.Weekday, Weekdays, true, date,
            () => Count(DateToCount(2000, 2099)));
    }

    private static Question DoomsdayNow()
    {
        var doomsday = YearDoomsdayCalculator.Calculate(ThisYear);
        return new("now-doomsday", $"Vilken veckodag är Doomsday {ThisYear}?",
            "Den veckodagen delar årets alla kända datum.",
            "Slå upp 12 december i en kalender. Doomsday är samma veckodag.",
            $"Doomsday {ThisYear} är en {Lower(doomsday)}. Då är även 4 april, 6 juni och 12 december en {Lower(doomsday)}.",
            (int)doomsday, Weekdays, true);
    }

    private static Question Now(int month, int day) => Now(new DateOnly(ThisYear, month, day));

    private static Question Now(DateOnly date)
    {
        var result = DoomsdayAlgorithm.Calculate(date);
        return new($"now-{date.Month}", $"Vilken veckodag är {DayMonth(date)} i år?",
            $"Utgå från Doomsday {date.Year}.",
            $"Doomsday {date.Year} är en {Lower(result.YearDoomsday)}. Börja på {DayMonth(result.MonthDoomsdayDate)}.",
            CountExplanation(result), (int)result.Weekday, Weekdays, true, date,
            () => Now(DateToCount(ThisYear, ThisYear)));
    }

    private static DateOnly DateToCount(int minYear, int maxYear)
    {
        while (true)
        {
            var date = RandomDateGenerator.Generate(minYear, maxYear);
            // The known date itself leaves nothing to count.
            if (date.Day != MonthDoomsdayProvider.GetDoomsdayForMonth(date.Month, DateTime.IsLeapYear(date.Year)))
                return date;
        }
    }

    private static Question Month(int month, bool leap = false)
    {
        int[] options = month switch
        {
            1 => [1, 2, 3, 4],
            2 => leap ? [26, 27, 28, 29] : [25, 26, 27, 28],
            3 => [5, 6, 7, 8],
            5 or 7 or 9 or 11 => [5, 7, 9, 11],
            _ => [4, 6, 8, 10, 12]
        };
        var answer = MonthDoomsdayProvider.GetDoomsdayForMonth(month, leap);
        var context = month <= 2 ? (leap ? "Det är skottår." : "Det är ett vanligt år.") : "Välj dagen som infaller på årets Doomsday.";
        var hint = month switch
        {
            1 => "Börja på 3 och lägg till en dag om det är skottår.",
            2 => "Vilken är månadens sista dag?",
            3 => "Räkna en vecka från sista februari.",
            5 or 9 => "Vänd på paret 9 och 5. Vilket av talen är månadens nummer?",
            7 or 11 => "Vänd på paret 7 och 11. Vilket av talen är månadens nummer?",
            _ => "Vilket nummer har månaden i kalendern?"
        };
        return new($"month-{month}-{leap}", $"Vilket datum i {MonthName(month)} är Doomsday?",
            context, hint, MonthDoomsdayProvider.GetInfoForMonth(month).Mnemonic, answer, options);
    }

    private static Question Century(int year)
    {
        var anchor = CenturyAnchorCalculator.Calculate(year);
        var start = year / 100 * 100;
        return new($"century-{year}", $"Vilket sekelankare har år {year}?",
            $"Året hör till {start}-talet.", "Räkna från 1800-talet med FrOTS. Varje bokstav står för en veckodag.",
            $"{start}-talet har {Lower(anchor)} som ankare. Det är dag {(int)anchor} när söndag räknas som 0.",
            (int)anchor, Weekdays, true, Variation: () => Century(Random.Shared.Next(start, start + 100)));
    }

    private static Question Split(int year, int part)
    {
        var (blocks, rest, extra, _) = YearDoomsdayCalculator.GetComponents(year, CenturyAnchorCalculator.Calculate(year));
        var last = year % 100;
        var century = year - last;
        // Years with at least one whole twelve, so that there is something to split.
        Question Another() => Split(Random.Shared.Next(century + 12, century + 100), part);
        var context = $"Använd de två sista siffrorna i {year}.";
        return part switch
        {
            0 => new($"blocks-{year}", $"Hur många hela tolvor ryms i {last}?", context,
                "Räkna uppåt med 12 i taget tills nästa tolva blir för stor.",
                $"{blocks} × 12 = {blocks * 12}. Nästa tolva ger {(blocks + 1) * 12}, som är för mycket.", blocks, OptionsAround(blocks, 8, last), Variation: Another),
            1 => new($"rest-{year}", $"Vad blir resten när du delar {last} med 12?", context,
                $"Antalet hela tolvor är {blocks}. Dra bort {blocks} × 12 från {last}.",
                $"{last} − {blocks} × 12 = {rest}. Varje år som blir över ger ett steg framåt.", rest, OptionsAround(rest, 11, last), Variation: Another),
            _ => new($"extra-{year}", $"Hur många hela fyror ryms i resten {rest}?",
                $"{last} = {blocks} × 12 + {rest}.", "Varje hel grupp om fyra år ger ett extra steg för skottdagen.",
                $"{rest} = {extra} × 4 + {rest % 4}. Lägg till {extra} extra steg utöver tolvorna och resten.", extra, [0, 1, 2], Variation: Another)
        };
    }

    /// <summary>
    /// Returns five consecutive options between 0 and <paramref name="max"/> that include the answer.
    /// The position of the answer varies with <paramref name="seed"/> so that it gives nothing away.
    /// </summary>
    private static int[] OptionsAround(int answer, int max, int seed) =>
        Enumerable.Range(Math.Clamp(answer - seed % 5, 0, max - 4), 5).ToArray();

    private static Question Year(int year)
    {
        var anchor = CenturyAnchorCalculator.Calculate(year);
        var century = year / 100 * 100;
        return new($"year-{year}", $"Vilken veckodag är Doomsday {year}?",
            $"Börja på {Lower(anchor)} ({(int)anchor}). Använd de två sista siffrorna, {year % 100}.",
            YearHint(year), YearExplanation(year), (int)YearDoomsdayCalculator.Calculate(year, anchor), Weekdays, true,
            Variation: () => Year(Random.Shared.Next(century, century + 100)));
    }

    private static Question Full(DateOnly date)
    {
        var (year, month, _) = date;
        var century = year / 100 * 100;
        var result = DoomsdayAlgorithm.Calculate(date);
        var leap = month <= 2 ? (result.IsLeapYear ? "Det är skottår. " : "Det är ett vanligt år. ") : "";
        return new($"full-{date:yyyyMMdd}", $"Vilken veckodag är {DayMonth(date)} {year}?",
            "Räkna i huvudet från seklet hela vägen till dagen.",
            $"Utgå från {Lower(result.CenturyAnchor)}. {YearHint(year)} {leap}Använd sedan {DayMonth(result.MonthDoomsdayDate)}.",
            $"{YearExplanation(year)} {leap}{CountExplanation(result)}", (int)result.Weekday, Weekdays, true, date,
            // January and February stay put to keep practising the leap year exception.
            () => Full(month <= 2
                ? RandomDateGenerator.GenerateForMonth(month, century, century + 99)
                : RandomDateGenerator.GenerateForCentury(century)));
    }

    private static string YearHint(int year)
    {
        var (blocks, rest, extra, _) = YearDoomsdayCalculator.GetComponents(year, CenturyAnchorCalculator.Calculate(year));
        return $"Lägg till {blocks} för tolvorna, {rest} för resten och {extra} för hela fyror. Dra bort 7 tills du har 0–6 kvar.";
    }

    public static string YearExplanation(int year)
    {
        var anchor = CenturyAnchorCalculator.Calculate(year);
        var (blocks, rest, extra, day) = YearDoomsdayCalculator.GetComponents(year, anchor);
        var sum = (int)anchor + blocks + rest + extra;
        var reduced = sum < 7 ? "" : $" − {sum / 7 * 7} = {(int)day}";
        return $"{year / 100 * 100}-talet ger {Lower(anchor)} ({(int)anchor}). {year % 100} ÷ 12 ger {blocks} i kvot och {rest} i rest. " +
            $"Resten ger {extra} extra steg för skottdagar. {(int)anchor} + {blocks} + {rest} + {extra} = {sum}." +
            $" Då får du {sum}{reduced}, alltså {Lower(day)}.";
    }

    private static string CountingHint(DoomsdayResult result)
    {
        var start = result.MonthDoomsdayDate;
        var (weeks, days) = WeekdayCalculator.SplitDistance(result.Date.Day - start.Day);
        if (days == 0) return "Efter en hel vecka är det samma veckodag igen.";
        var from = weeks == 0
            ? "Börja på den kända dagen."
            : $"Hoppa hela veckor till {DayMonth(start.AddDays(weeks * 7))}. Det är samma veckodag.";
        return $"{from} Gå sedan {Math.Abs(days)} steg {Direction(days)}. Startdagen räknas som noll.";
    }

    public static string CountExplanation(DoomsdayResult result)
    {
        var start = result.MonthDoomsdayDate;
        var weekday = Lower(result.YearDoomsday);
        var (weeks, days) = WeekdayCalculator.SplitDistance(result.Date.Day - start.Day);
        var known = $"{DayMonth(start)} är en {weekday}.";
        if (weeks == 0 && days == 0) return $"{known} Du står redan på rätt datum.";
        if (days == 0) return $"{known} Skillnaden är {Math.Abs(weeks) * 7} dagar, alltså hela veckor. Veckodagen blir densamma.";
        var jump = weeks == 0 ? "" :
            $" Hoppa {Math.Abs(weeks) * 7} dagar {Direction(weeks)} till {DayMonth(start.AddDays(weeks * 7))}, som också är en {weekday}.";
        var path = Enumerable.Range(0, Math.Abs(days) + 1).Select(i =>
            Lower(WeekdayCalculator.Calculate(start.Day + i * Math.Sign(days), start.Day, result.YearDoomsday)));
        return $"{known}{jump} Gå {Math.Abs(days)} steg {Direction(days)}. {string.Join(" → ", path)}.";
    }

    private static string Direction(int days) => days < 0 ? "bakåt" : "framåt";
    private static string DayMonth(DateOnly date) => $"{date.Day} {MonthName(date.Month)}";
    private static string MonthName(int month) => MonthDoomsdayProvider.GetInfoForMonth(month).MonthName.ToLowerInvariant();
    private static string Lower(Weekday day) => day.ToString().ToLowerInvariant();
}
