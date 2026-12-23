using DoomsdayTraining.Domain.Services;
using DoomsdayTraining.Domain.Study;

namespace DoomsdayTraining.Web;

public enum DatePeriod { ThisYear, Century2000, Century1900, Century2100, All }

internal static class DatePeriodExtensions
{
    internal static string Label(this DatePeriod period) => period switch
    {
        DatePeriod.ThisYear => $"I år, {DateTime.Today.Year} (enklast)",
        DatePeriod.Century2000 => "2000-talet",
        DatePeriod.Century1900 => "1900-talet",
        DatePeriod.Century2100 => "2100-talet",
        _ => $"Alla sekel ({RandomDateGenerator.AllCenturiesMinYear}–{RandomDateGenerator.AllCenturiesMaxYear})"
    };

    internal static DateOnly RandomDate(this DatePeriod period) => period switch
    {
        DatePeriod.ThisYear => RandomDateGenerator.Generate(DateTime.Today.Year, DateTime.Today.Year),
        DatePeriod.Century2000 => RandomDateGenerator.GenerateForCentury(2000),
        DatePeriod.Century1900 => RandomDateGenerator.GenerateForCentury(1900),
        DatePeriod.Century2100 => RandomDateGenerator.GenerateForCentury(2100),
        _ => RandomDateGenerator.Generate(RandomDateGenerator.AllCenturiesMinYear, RandomDateGenerator.AllCenturiesMaxYear)
    };

    internal static Topic Topic(this DatePeriod period) =>
        period == DatePeriod.ThisYear ? Domain.Study.Topic.ThisYear : Domain.Study.Topic.FullDate;
}
