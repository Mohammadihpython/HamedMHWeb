using System.Globalization;

namespace PersonalSite.Application;

public static class PersianNumbers
{
    private const string GroupSeparator = "\u066C"; // ٬

    public static string ToPersian(this int value) => FormatGrouped(value.ToString("N0", CultureInfo.InvariantCulture));

    public static string ToPersian(this long value) => FormatGrouped(value.ToString("N0", CultureInfo.InvariantCulture));

    private static string FormatGrouped(string grouped) =>
        grouped.Replace(",", GroupSeparator).TranslateDigits();

    public static string ToPersian(this double value) =>
        value.ToString("0.#", CultureInfo.InvariantCulture).TranslateDigits();

    public static string ToPersianPlain(this int value) => value.ToString(CultureInfo.InvariantCulture)
        .TranslateDigits();

    public static string TranslateDigits(this string value)
    {
        const string latin = "0123456789";
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        var chars = value.Select(c =>
        {
            var idx = latin.IndexOf(c);
            return idx >= 0 ? persian[idx] : c;
        }).ToArray();
        return new string(chars);
    }

    /// <summary>"۳ روز پیش" style relative labels.</summary>
    public static string RelativeTime(DateTime utcValue, DateTime? nowUtc = null)
    {
        if (utcValue == default) return "—";
        var now = nowUtc ?? DateTime.UtcNow;
        var span = now - utcValue;
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;

        return span.TotalMinutes switch
        {
            < 1 => "همین الان",
            < 60 => $"{((int)span.TotalMinutes).ToPersian()} دقیقه پیش",
            _ => span.TotalHours switch
            {
                < 24 => $"{((int)span.TotalHours).ToPersian()} ساعت پیش",
                _ => span.TotalDays switch
                {
                    < 30 => $"{((int)span.TotalDays).ToPersian()} روز پیش",
                    < 365 => $"{((int)(span.TotalDays / 30)).ToPersian()} ماه پیش",
                    _ => $"{((int)(span.TotalDays / 365)).ToPersian()} سال پیش"
                }
            }
        };
    }

    private static readonly PersianCalendar Pc = new();

    private static readonly string[] ShamsiMonths =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];

    public static string PersianDate(DateTime utcValue)
    {
        if (utcValue == default) return "—";
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcValue, DateTimeKind.Utc), tz);
        var y = Pc.GetYear(local);
        var m = Pc.GetMonth(local);
        var d = Pc.GetDayOfMonth(local);
        return $"{y}/{m}/{d}".TranslateDigits();
    }

    public static string PersianDateFull(DateTime utcValue)
    {
        if (utcValue == default) return "—";
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcValue, DateTimeKind.Utc), tz);
        var y = Pc.GetYear(local);
        var m = Pc.GetMonth(local);
        var d = Pc.GetDayOfMonth(local);
        return $"{d} {ShamsiMonths[m - 1]} {y}".TranslateDigits();
    }
}
