using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace HaparootSpaceCore.Services
{
    // SMS login codes: 5 digits, valid for 2 minutes, 5 tries, stored only as an HMAC.
    public class OtpServices : IOtp
    {
        public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(90);
        public const int MaxCodesPerPhonePerHour = 5;
        public const int MaxCodesPerIpPerHour = 20;
        public const int MaxAttemptsPerCode = 5;

        // Used only when no Otp:Pepper is configured (codes then stop working after a restart, which is fine).
        private static readonly byte[] FallbackPepper = RandomNumberGenerator.GetBytes(32);

        private readonly HaparotContext _context;
        private readonly ISmsSender _sms;
        private readonly ILogger<OtpServices> _logger;
        private readonly byte[] _pepper;

        public OtpServices(HaparotContext context, ISmsSender sms, ILogger<OtpServices> logger, IConfiguration configuration)
        {
            _context = context;
            _sms = sms;
            _logger = logger;
            var configured = configuration["Otp:Pepper"];
            _pepper = string.IsNullOrWhiteSpace(configured) ? FallbackPepper : Encoding.UTF8.GetBytes(configured);
        }

        private string Hash(string phone, string code)
        {
            using var hmac = new HMACSHA256(_pepper);
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(phone + ":" + code)));
        }

        public async Task<OtpSendResult> SendCode(string phoneNumber, string? requestIp)
        {
            try
            {
                var phone = PersianText.NormalizePhone(phoneNumber);
                if (!PersianText.IsIranMobile(phone))
                    return new OtpSendResult(OtpSendStatus.Error);

                var now = DateTime.UtcNow;
                var hourAgo = now.AddHours(-1);

                var last = await _context.OtpCodes
                    .Where(o => o.PhoneNumber == phone)
                    .OrderByDescending(o => o.CreatedAt)
                    .FirstOrDefaultAsync();
                if (last is not null && now - last.CreatedAt < ResendCooldown)
                    return new OtpSendResult(OtpSendStatus.TooSoon, (int)Math.Ceiling((ResendCooldown - (now - last.CreatedAt)).TotalSeconds));

                var perPhone = await _context.OtpCodes.CountAsync(o => o.PhoneNumber == phone && o.CreatedAt >= hourAgo);
                var perIp = requestIp is null ? 0 : await _context.OtpCodes.CountAsync(o => o.RequestIp == requestIp && o.CreatedAt >= hourAgo);
                if (perPhone >= MaxCodesPerPhonePerHour || perIp >= MaxCodesPerIpPerHour)
                {
                    _logger.LogWarning("OTP limit reached (phone {PhoneCount}/h, ip {IpCount}/h).", perPhone, perIp);
                    return new OtpSendResult(OtpSendStatus.TooManyRequests);
                }

                // Only the newest code is valid.
                await _context.OtpCodes
                    .Where(o => o.PhoneNumber == phone && !o.IsUsed)
                    .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsUsed, true));

                var code = RandomNumberGenerator.GetInt32(10000, 100000).ToString();
                _context.OtpCodes.Add(new OtpCode
                {
                    PhoneNumber = phone,
                    CodeHash = Hash(phone, code),
                    ExpiresAt = now.Add(CodeLifetime),
                    RequestIp = requestIp,
                    CreatedAt = now
                });
                await _context.SaveChangesAsync();

                if (!await _sms.SendOtp(phone, code))
                    return new OtpSendResult(OtpSendStatus.SmsFailed);

                return new OtpSendResult(OtpSendStatus.Sent, (int)ResendCooldown.TotalSeconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send OTP.");
                return new OtpSendResult(OtpSendStatus.Error);
            }
        }

        public async Task<OtpVerifyStatus> VerifyCode(string phoneNumber, string code)
        {
            try
            {
                var phone = PersianText.NormalizePhone(phoneNumber);
                var digits = PersianText.NormalizeDigits(code);

                var otp = await _context.OtpCodes
                    .Where(o => o.PhoneNumber == phone && !o.IsUsed)
                    .OrderByDescending(o => o.CreatedAt)
                    .FirstOrDefaultAsync();
                if (otp is null)
                    return OtpVerifyStatus.Invalid;

                if (otp.ExpiresAt < DateTime.UtcNow)
                {
                    otp.IsUsed = true;
                    await _context.SaveChangesAsync();
                    return OtpVerifyStatus.Expired;
                }

                var expected = Encoding.ASCII.GetBytes(otp.CodeHash);
                var actual = Encoding.ASCII.GetBytes(Hash(phone, digits));
                if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                {
                    otp.FailedAttempts++;
                    if (otp.FailedAttempts >= MaxAttemptsPerCode)
                    {
                        otp.IsUsed = true;
                        await _context.SaveChangesAsync();
                        return OtpVerifyStatus.TooManyAttempts;
                    }
                    await _context.SaveChangesAsync();
                    return OtpVerifyStatus.Invalid;
                }

                otp.IsUsed = true;
                await _context.SaveChangesAsync();
                return OtpVerifyStatus.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to verify OTP.");
                return OtpVerifyStatus.Error;
            }
        }
    }
}
