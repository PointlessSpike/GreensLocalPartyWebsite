using System.Globalization;

namespace GreensLocalPartyWebsite.Helpers
{
    public static class DateHelper
    {
        public const string CalendarTimeZoneId = "Europe/London";

        public static string ToDisplayDate(this DateTime date)
        {
            int day = date.Day;

            string suffix = (day % 10 == 1 && day != 11) ? "st" :
            (day % 10 == 2 && day != 12) ? "nd" :
            (day % 10 == 3 && day != 13) ? "rd" : "th";
            return $"{date:dddd}, {day}{suffix} {date:MMMM yyyy}";
        }

        public static string ToCalendarUtcStamp(this DateTime date)
        {
            return date
                .AsUnitedKingdomLocalTime()
                .ToUniversalTime()
                .ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        }

        public static string ToCalendarIsoUtc(this DateTime date)
        {
            return date
                .AsUnitedKingdomLocalTime()
                .ToUniversalTime()
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        private static DateTimeOffset AsUnitedKingdomLocalTime(this DateTime date)
        {
            var ukTimeZone = GetUnitedKingdomTimeZone();
            var localWallClockTime = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
            return new DateTimeOffset(localWallClockTime, ukTimeZone.GetUtcOffset(localWallClockTime));
        }

        private static TimeZoneInfo GetUnitedKingdomTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(CalendarTimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
            }
        }
    }
}
