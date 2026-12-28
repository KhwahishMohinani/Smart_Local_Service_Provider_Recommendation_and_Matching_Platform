using System.Globalization;
using SmartService.Application.Common.Exceptions;

namespace SmartService.Application.Dashboard;

public sealed record DashboardMonth(DateOnly FirstDay)
{
    private const string Format = "yyyy-MM";
    private const int MinYear = 2000;
    private const int MaxYear = 2100;

    public DateTime StartsAt => FirstDay.ToDateTime(TimeOnly.MinValue);

    public DateTime EndsAt => StartsAt.AddMonths(1);

    public IEnumerable<DateOnly> Days =>
        Enumerable.Range(0, DateTime.DaysInMonth(FirstDay.Year, FirstDay.Month)).Select(FirstDay.AddDays);

    public static DashboardMonth Parse(string? value, DateTime localNow)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new DashboardMonth(new DateOnly(localNow.Year, localNow.Month, 1));
        }

        if (!DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay))
        {
            throw new RequestValidationException("Month must be in yyyy-MM format.");
        }

        if (firstDay.Year is < MinYear or > MaxYear)
        {
            throw new RequestValidationException($"Month must be between {MinYear} and {MaxYear}.");
        }

        return new DashboardMonth(firstDay);
    }

    public override string ToString() => FirstDay.ToString(Format, CultureInfo.InvariantCulture);
}
