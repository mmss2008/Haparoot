namespace HaparootSpace.Infrastructure
{
    // Product photo uploads: size limit, real-content check (magic bytes), random file names,
    // stored outside wwwroot so nothing uploaded can ever run as code.
    public class ImageUploadService
    {
        public const long MaxBytes = 2 * 1024 * 1024;
        public const string PublicPrefix = "/uploads";

        private readonly string _root;
        private readonly ILogger<ImageUploadService> _logger;

        public ImageUploadService(IWebHostEnvironment env, IConfiguration config, ILogger<ImageUploadService> logger)
        {
            _root = ResolveRoot(env, config);
            _logger = logger;
        }

        public static string ResolveRoot(IWebHostEnvironment env, IConfiguration config)
        {
            var configured = config["Uploads:Path"];
            return string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(env.ContentRootPath, "App_Data", "uploads")
                : configured;
        }

        public record UploadResult(bool Ok, string? Url, string? Error);

        public async Task<UploadResult> SaveProductImage(IFormFile file)
        {
            if (file.Length == 0)
                return new UploadResult(false, null, "فایل خالی است.");
            if (file.Length > MaxBytes)
                return new UploadResult(false, null, "حجم عکس باید کمتر از ۲ مگابایت باشد.");

            var header = new byte[12];
            await using (var probe = file.OpenReadStream())
            {
                var read = await probe.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                if (read < header.Length)
                    return new UploadResult(false, null, "فایل عکس معتبر نیست.");
            }

            var ext = DetectExtension(header);
            if (ext is null)
                return new UploadResult(false, null, "فقط عکس JPG، PNG یا WEBP قبول است.");

            try
            {
                var folder = Path.Combine(_root, "products");
                Directory.CreateDirectory(folder);
                var name = $"{Guid.NewGuid():N}{ext}";
                var path = Path.Combine(folder, name);
                await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                {
                    await file.CopyToAsync(target);
                }
                return new UploadResult(true, $"{PublicPrefix}/products/{name}", null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save uploaded image.");
                return new UploadResult(false, null, "ذخیره عکس انجام نشد.");
            }
        }

        public void DeleteIfUploaded(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(PublicPrefix + "/products/", StringComparison.Ordinal))
                return;
            var name = Path.GetFileName(url);
            var path = Path.Combine(_root, "products", name);
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete old image {Name}.", name);
            }
        }

        private static string? DetectExtension(byte[] h)
        {
            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return ".png";
            if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
            return null;
        }
    }
}
