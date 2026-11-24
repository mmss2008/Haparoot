using HaparootSpaceDataLayer.Tools;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HaparootSpaceDataLayer.Validation
{
    // Rejects text that carries markup or script ("HTML bomb" / stored-XSS attempts) before it reaches
    // the database. Razor still HTML-encodes everything on output; this is the second layer.
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed partial class NoHtmlAttribute : ValidationAttribute
    {
        public NoHtmlAttribute() : base("{0} نباید شامل تگ HTML یا کد باشد.") { }

        public override bool IsValid(object? value)
        {
            if (value is not string s || s.Length == 0)
                return true;
            return !DangerousRegex().IsMatch(s) && !s.Any(c => char.IsControl(c) && c is not '\r' and not '\n' and not '\t');
        }

        [GeneratedRegex(@"[<>]|&#|javascript:|vbscript:|data:text/html|on\w+\s*=", RegexOptions.IgnoreCase)]
        private static partial Regex DangerousRegex();
    }

    // Iranian mobile number, accepts Persian digits and +98 / 0098 prefixes.
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class IranMobileAttribute : ValidationAttribute
    {
        public IranMobileAttribute() : base("شماره موبایل معتبر نیست (مثال: ۰۹۱۲۱۲۳۴۵۶۷).") { }

        public override bool IsValid(object? value) =>
            value is null || (value is string s && (s.Length == 0 || PersianText.IsIranMobile(s)));
    }
}
