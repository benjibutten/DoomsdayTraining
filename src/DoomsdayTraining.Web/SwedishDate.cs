namespace DoomsdayTraining.Web;

internal static class SwedishDate
{
    internal static string Ordinal(int day) =>
        day is 1 or 2 or 21 or 22 or 31 ? $"{day}:a" : $"{day}:e";
}
