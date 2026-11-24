namespace HaparootSpaceCore.Interfaces
{
    public enum OtpSendStatus
    {
        Sent = 0,
        TooSoon = 1,       // a code was sent moments ago
        TooManyRequests = 2, // hourly limit for this phone or IP reached
        SmsFailed = 3,
        Error = 4
    }

    public enum OtpVerifyStatus
    {
        Success = 0,
        Invalid = 1,
        Expired = 2,
        TooManyAttempts = 3,
        Error = 4
    }

    public record OtpSendResult(OtpSendStatus Status, int WaitSeconds = 0);

    public interface IOtp
    {
        Task<OtpSendResult> SendCode(string phoneNumber, string? requestIp);
        Task<OtpVerifyStatus> VerifyCode(string phoneNumber, string code);
    }

    public interface ISmsSender
    {
        Task<bool> SendOtp(string phoneNumber, string code);
    }
}
