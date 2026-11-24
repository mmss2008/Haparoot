using HaparootSpaceCore.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace HaparootSpaceCore.Services
{
    // Settings under "Sms" in appsettings / user-secrets / environment variables.
    public class SmsOptions
    {
        public string Provider { get; set; } = "Log"; // Log | Kavenegar | SmsIr
        public string? ApiKey { get; set; }
        public string? Template { get; set; }        // Kavenegar verify template name
        public int TemplateId { get; set; }          // SMS.ir verify template id
        public string ParameterName { get; set; } = "Code"; // SMS.ir template parameter
    }

    // No SMS provider yet: in Development the code is written to the log so you can test logins.
    // In Production it refuses, so codes are never leaked into log files.
    public class LogSmsSender : ISmsSender
    {
        private readonly ILogger<LogSmsSender> _logger;
        private readonly IHostEnvironment _env;

        public LogSmsSender(ILogger<LogSmsSender> logger, IHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public Task<bool> SendOtp(string phoneNumber, string code)
        {
            if (_env.IsDevelopment())
            {
                _logger.LogWarning("[DEV SMS] login code for {Phone}: {Code}", phoneNumber, code);
                return Task.FromResult(true);
            }

            _logger.LogError("No SMS provider is configured (Sms:Provider). The login code could not be sent.");
            return Task.FromResult(false);
        }
    }

    public class KavenegarSmsSender : ISmsSender
    {
        private readonly HttpClient _http;
        private readonly SmsOptions _options;
        private readonly ILogger<KavenegarSmsSender> _logger;

        public KavenegarSmsSender(HttpClient http, SmsOptions options, ILogger<KavenegarSmsSender> logger)
        {
            _http = http;
            _options = options;
            _logger = logger;
        }

        public async Task<bool> SendOtp(string phoneNumber, string code)
        {
            try
            {
                var url = $"https://api.kavenegar.com/v1/{Uri.EscapeDataString(_options.ApiKey ?? "")}/verify/lookup.json" +
                          $"?receptor={Uri.EscapeDataString(phoneNumber)}&token={Uri.EscapeDataString(code)}" +
                          $"&template={Uri.EscapeDataString(_options.Template ?? "")}";
                using var response = await _http.GetAsync(url);
                if (response.IsSuccessStatusCode)
                    return true;
                _logger.LogError("Kavenegar returned HTTP {Status}.", (int)response.StatusCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Kavenegar request failed.");
                return false;
            }
        }
    }

    public class SmsIrSender : ISmsSender
    {
        private readonly HttpClient _http;
        private readonly SmsOptions _options;
        private readonly ILogger<SmsIrSender> _logger;

        public SmsIrSender(HttpClient http, SmsOptions options, ILogger<SmsIrSender> logger)
        {
            _http = http;
            _options = options;
            _logger = logger;
        }

        public async Task<bool> SendOtp(string phoneNumber, string code)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sms.ir/v1/send/verify")
                {
                    Content = JsonContent.Create(new
                    {
                        mobile = phoneNumber,
                        templateId = _options.TemplateId,
                        parameters = new[] { new { name = _options.ParameterName, value = code } }
                    })
                };
                request.Headers.Add("x-api-key", _options.ApiKey);
                request.Headers.Accept.ParseAdd("application/json");
                using var response = await _http.SendAsync(request);
                var body = await response.Content.ReadAsStringAsync();

                // SMS.ir answers {"status":1,...} on success; otherwise "message" explains why
                // (wrong key, wrong template id, low credit). The message never contains the code.
                int status = 0;
                string? message = null;
                try
                {
                    using var json = JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.Number)
                        status = s.GetInt32();
                    if (json.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                        message = m.GetString();
                }
                catch (JsonException) { }

                if (response.IsSuccessStatusCode && status == 1)
                    return true;

                _logger.LogError("SMS.ir did not send the code: HTTP {Http}, status {Status}, message {Message}.",
                    (int)response.StatusCode, status, message);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMS.ir request failed.");
                return false;
            }
        }
    }
}
