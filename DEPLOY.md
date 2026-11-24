# هپروت — راه‌اندازی و انتشار

## ساختار پروژه

| پروژه | کار |
|---|---|
| `HaparootSpaceDataLayer` | موجودیت‌ها (Entities)، `HaparotContext`، مایگریشن‌ها، ViewModelها، اعتبارسنجی ورودی |
| `HaparootSpaceCore` | Interfaceها و Serviceها (سبد، سفارش، ورود پیامکی، …) + `AddHaparootCore` و `DbSeeder` |
| `HaparootSpace` (MVC) | سایت اصلی: خانه، خوردنی فروشی، خنزر پنزر فروشی، سبد، پروفایل، لوکیشن، درباره ما، پنل ادمین و سوپرادمین |
| `HaparootSpaceMenu` (Blazor) | منوی کافه؛ روی سرور زیرِ `/menu/` اجرا می‌شود |

هر دو برنامه‌ی وب از **یک** دیتابیس SQL Server و همان Core/DataLayer استفاده می‌کنند.

## اجرای محلی (بدون SQL Server)

در حالت Development، دیتابیس SQLite است (`HaparootSpace/App_Data/haparoot-dev.db`) و کد ورود پیامکی در لاگ کنسول چاپ می‌شود.

```bash
dotnet user-secrets set "Seed:SuperAdmin:Phone" "09xxxxxxxxx" --project HaparootSpace
dotnet user-secrets set "Seed:SuperAdmin:Password" "<a strong password>" --project HaparootSpace
dotnet run --project HaparootSpace --launch-profile http      # http://localhost:5153
dotnet run --project HaparootSpaceMenu --launch-profile http  # http://localhost:5252
```

ورود کارکنان: `/staff/login` — ورود مشتری: `/login`

## انتشار روی ویندوز سرور (IIS)

> **راه پیشنهادی:** اسکریپت‌های پوشه‌ی [`deploy/`](deploy/README.md). `Build-Package.ps1` بسته را می‌سازد و `Install-Haparoot.ps1` روی سرور همه‌ی مراحل زیر را خودکار انجام می‌دهد. توضیحات پایین برای وقتی است که بخواهید دستی نصب کنید.

### پیش‌نیازهای سرور
1. **IIS** همراه با قابلیت **WebSocket Protocol** (منوی Blazor به آن نیاز دارد).
2. **ASP.NET Core 10 Hosting Bundle**.
3. **SQL Server** (نسخه‌ی Express کافی است).
4. گواهی **SSL** برای دامنه.

### ساخت خروجی
```bash
dotnet publish HaparootSpace -c Release -o publish/site
dotnet publish HaparootSpaceMenu -c Release -o publish/menu
```

### چیدمان در IIS
- سایت `Haparoot` → پوشه‌ی `publish/site` (Application Pool: *No Managed Code*)
- زیر همین سایت یک **Application** با نام `menu` → پوشه‌ی `publish/menu` (Application Pool جدا)
- در `appsettings.Production.json` سایت اصلی: `"Site": { "MenuUrl": "/menu/" }`

### تنظیمات محرمانه (در گیت نگذارید)
روی سرور با **Environment Variable** در Application Pool یا فایل `appsettings.Production.json` کنار برنامه:

| کلید | توضیح |
|---|---|
| `ConnectionStrings__Haparoot` | رشته اتصال SQL Server (برای هر دو برنامه) |
| `Seed__SuperAdmin__Phone` / `Seed__SuperAdmin__Password` | فقط برای اولین اجرا؛ بعد پاک شود |
| `Sms__Provider` | `Kavenegar` یا `SmsIr` |
| `Sms__ApiKey`، `Sms__Template` (کاوه‌نگار) یا `Sms__TemplateId` (SMS.ir) | تنظیمات پیامک |
| `Otp__Pepper` | یک رشته‌ی تصادفی طولانی |
| `Uploads__Path` | پوشه‌ی عکس محصولات بیرون از پوشه‌ی انتشار، مثل `D:\HaparootData\uploads` |
| `DataProtection__KeysPath` | پوشه‌ی کلیدهای کوکی، مثل `D:\HaparootData\keys` |

> بدون تنظیم `Sms__Provider` در حالت Production، ورود پیامکی کار نمی‌کند (کد هیچ‌وقت در لاگ نوشته نمی‌شود).

مایگریشن دیتابیس هنگام اجرای سایت اصلی خودکار انجام می‌شود (`Database:MigrateOnStartup`).

## امنیت (خلاصه)
- همه‌ی کوئری‌ها با EF Core و پارامتری هستند؛ هیچ SQL خامی وجود ندارد (ضد SQL Injection).
- Razor همه‌ی خروجی‌ها را encode می‌کند. ورودی‌های متنی هم با `[NoHtml]` تگ و اسکریپت را رد می‌کنند. CSP هم اجرای اسکریپتِ inline را می‌بندد (ضد XSS و HTML injection).
- توکن ضد CSRF روی همه‌ی فرم‌ها اعمال می‌شود. کوکی‌ها HttpOnly و Secure هستند.
- محدودیت نرخ درخواست برای هر IP (کلی، ارسال کد، ورود، فرم‌ها، سبد)، همراه با فیلد تله‌ی ربات (honeypot) و سقف حجم درخواست (ضد flood و "HTML bomb").
- رمزها با PBKDF2 هش می‌شوند و بعد از ۵ تلاش ناموفق، حساب ۱۵ دقیقه قفل می‌شود. کد پیامکی ۲ دقیقه اعتبار دارد، حداکثر ۵ بار امتحان می‌شود و فقط هشِ آن ذخیره می‌شود.
- آپلود عکس فقط برای JPG/PNG/WEBP مجاز است. نوع فایل با بایت‌های واقعی‌اش بررسی می‌شود، نام فایل تصادفی است و فایل بیرون از wwwroot ذخیره می‌شود.
- تغییر نقش، رمز یا غیرفعال‌سازی کاربر، او را فوراً از همه‌ی دستگاه‌ها خارج می‌کند. سایت همیشه حداقل یک سوپرادمین نگه می‌دارد.
