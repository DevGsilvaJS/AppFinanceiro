namespace MeuFinanceiro.Domain.Common;

public static class PostingCalendar
{
    public const int MinDay = 1;
    public const int MaxDay = 31;

    public static int EnsureDay(int day)
    {
        if (day < MinDay || day > MaxDay)
            throw new DomainException("O dia de lançamento deve estar entre 1 e 31.");

        return day;
    }

    public static DateTime DueDate(int year, int month, int postingDay)
    {
        EnsureDay(postingDay);
        var day = Math.Min(postingDay, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc);
    }

    public static (int Year, int Month) MonthOf(DateTime date)
    {
        var utc = UtcDateTime.Normalize(date);
        return (utc.Year, utc.Month);
    }

    public static IEnumerable<(int Year, int Month)> MonthsInclusive(
        DateTime start,
        DateTime end)
    {
        var from = MonthOf(start);
        var to = MonthOf(end);
        var year = from.Year;
        var month = from.Month;

        while (year < to.Year || (year == to.Year && month <= to.Month))
        {
            yield return (year, month);
            month++;
            if (month > 12)
            {
                month = 1;
                year++;
            }
        }
    }
}
