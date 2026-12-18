namespace Teste_Pratico.Application.Services;

internal static class WeekDateRange
{
    public static (DateTime Start, DateTime End) From(DateTime referenceDate)
    {
        var start = referenceDate.Date.AddDays(-(((int)referenceDate.DayOfWeek + 6) % 7));
        return (start, start.AddDays(7).AddTicks(-1));
    }
}
