using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HaparootSpaceDataLayer.Tools
{
    // Small helpers for Persian input/output, shared by every layer.
    public static partial class PersianText
    {
        private static readonly char[] PersianDigits = { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };

        // Converts Persian/Arabic digits to ASCII and keeps only digits (and a leading +).
        public static string NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return string.Empty;

            var sb = new StringBuilder();
            foreach (var c in phone.Trim())
            {
                if (char.IsDigit(c))
                    sb.Append((int)char.GetNumericValue(c));
                else if (c == '+' && sb.Length == 0)
                    sb.Append(c);
            }

            // +989121234567 / 00989121234567 / 989121234567 / 9121234567 -> 09121234567
            var digits = sb.ToString().TrimStart('+');
            if (digits.StartsWith("0098")) digits = "0" + digits[4..];
            else if (digits.StartsWith("98") && digits.Length == 12) digits = "0" + digits[2..];
            else if (digits.StartsWith('9') && digits.Length == 10) digits = "0" + digits;
            return digits;
        }

        public static bool IsIranMobile(string? phone) => IranMobileRegex().IsMatch(NormalizePhone(phone));

        // Readable URL part: "کیک خامه‌ای (شکلاتی)" -> "کیک-خامه-ای-شکلاتی"
        public static string Slug(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "item";
            var sb = new StringBuilder();
            var dash = false;
            foreach (var c in text.Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                    dash = false;
                }
                else if (!dash && sb.Length > 0)
                {
                    sb.Append('-'); // spaces, ZWNJ, punctuation
                    dash = true;
                }
                if (sb.Length >= 60)
                    break;
            }
            var slug = sb.ToString().Trim('-');
            return slug.Length == 0 ? "item" : slug;
        }

        // ASCII digits only (for OTP codes typed with a Persian keyboard).
        public static string NormalizeDigits(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            var sb = new StringBuilder(value.Length);
            foreach (var c in value.Trim())
                sb.Append(char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c);
            return sb.ToString();
        }

        public static string ToPersianDigits(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
                sb.Append(c is >= '0' and <= '9' ? PersianDigits[c - '0'] : c);
            return sb.ToString();
        }

        public static string ToPersianDigits(long value) => ToPersianDigits(value.ToString(CultureInfo.InvariantCulture));

        // 310000 -> "۳۱۰٬۰۰۰ تومان"
        public static string Toman(decimal amount)
        {
            var n = decimal.Round(amount, 0).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '٬');
            return ToPersianDigits(n) + " تومان";
        }

        // Compact cafe-menu style in thousands: 310000 -> "۳۱۰"
        public static string ThousandToman(decimal amount)
        {
            var k = amount / 1000m;
            var s = k == decimal.Truncate(k)
                ? decimal.Truncate(k).ToString(CultureInfo.InvariantCulture)
                : k.ToString("0.#", CultureInfo.InvariantCulture);
            return ToPersianDigits(s);
        }

        // Masks a phone for display: 09121234567 -> ۰۹۱۲***۴۵۶۷
        public static string MaskPhone(string phone)
        {
            var p = NormalizePhone(phone);
            if (p.Length < 8) return ToPersianDigits(p);
            return ToPersianDigits(p[..4] + "***" + p[^4..]);
        }

        // All dates are stored in UTC; the database hands them back as "Unspecified", so treat those as UTC too.
        public static string ShamsiDate(DateTime utc)
        {
            var asUtc = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            var local = TimeZoneInfo.ConvertTimeFromUtc(asUtc, IranTimeZone);
            var pc = new PersianCalendar();
            return ToPersianDigits($"{pc.GetYear(local):0000}/{pc.GetMonth(local):00}/{pc.GetDayOfMonth(local):00} - {local:HH:mm}");
        }

        // Midnight in Tehran, expressed in UTC (for "today" reports).
        public static DateTime IranTodayStartUtc()
        {
            var iranNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IranTimeZone);
            return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(iranNow.Date, DateTimeKind.Unspecified), IranTimeZone);
        }

        private static readonly TimeZoneInfo IranTimeZone = FindIranTimeZone();

        private static TimeZoneInfo FindIranTimeZone()
        {
            foreach (var id in new[] { "Iran Standard Time", "Asia/Tehran" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return TimeZoneInfo.CreateCustomTimeZone("IRST", TimeSpan.FromHours(3.5), "IRST", "IRST");
        }

        [GeneratedRegex(@"^09\d{9}$")]
        private static partial Regex IranMobileRegex();
    }
}
