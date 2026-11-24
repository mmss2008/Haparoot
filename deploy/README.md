# نصب هپروت روی ویندوز سرور

برای نصب یا به‌روزرسانی فقط **یک اسکریپت** لازم است: `Install-Haparoot.ps1`. چیزی که نیست را نصب می‌کند و هر بار هم می‌شود دوباره اجرایش کرد.

## ۱) روی کامپیوتر خودتان: ساخت بسته
```powershell
.\deploy\Build-Package.ps1
```
خروجی یک فایل `artifacts\HaparootPackage-<تاریخ>.zip` است.

اگر سرور نمی‌تواند از مایکروسافت فایل دانلود کند، از گزینه‌ی `-IncludeHostingBundle` استفاده کنید تا نصب‌کننده‌ی ASP.NET Core هم داخل بسته قرار بگیرد (حدود ۱۰۰ مگابایت).

## ۲) روی سرور (با Remote Desktop)
1. فایل zip را به سرور کپی کنید و از حالت فشرده دربیاورید، مثلاً در `C:\Deploy\Haparoot`.
2. **Windows PowerShell** را با **Run as Administrator** باز کنید. (PowerShell 7 نه.)
3. به آن پوشه بروید و اجازه‌ی اجرای اسکریپت را فقط برای همین پنجره بدهید:
   ```powershell
   cd C:\Deploy\Haparoot
   Set-ExecutionPolicy -Scope Process Bypass
   ```
4. **اول فقط بررسی** (هیچ چیزی را تغییر نمی‌دهد و می‌گوید IIS، Hosting Bundle و SQL Server نصب هستند یا نه):
   ```powershell
   .\Install-Haparoot.ps1 -CheckOnly
   ```
5. **نصب اول**. رمز سوپرادمین و کلید SMS.ir را خود اسکریپت به‌صورت مخفی می‌پرسد:
   ```powershell
   .\Install-Haparoot.ps1 -Domain haparoot.ir -SuperAdminPhone 09xxxxxxxxx -SmsTemplateId <شناسه قالب> -SmsParameterName Code
   ```
   - اگر هنوز دامنه ندارید، `-Domain` را حذف کنید. سایت روی IP سرور (پورت ۸۰) بالا می‌آید.
   - `-SmsParameterName` همان اسم متغیری است که در قالب SMS.ir تعریف کرده‌اید (مثلاً `Code`).
6. **به‌روزرسانی‌های بعدی**: بسته‌ی جدید را باز کنید و فقط این را اجرا کنید (همه‌ی تنظیمات و رمزها حفظ می‌شوند):
   ```powershell
   .\Install-Haparoot.ps1 -Domain haparoot.ir
   ```

## ۳) HTTPS (پیش از شروع کار واقعی ضروری است)
1. گواهی رایگان Let's Encrypt را با [win-acme](https://www.win-acme.com/) برای دامنه بگیرید، یا گواهی خریداری‌شده را در `LocalMachine\My` نصب کنید.
2. اسکریپت را با Thumbprint گواهی دوباره اجرا کنید:
   ```powershell
   .\Install-Haparoot.ps1 -Domain haparoot.ir -CertThumbprint <thumbprint>
   ```
بعد از فعال شدن HTTPS، سایت خودش همه‌ی درخواست‌ها را به HTTPS می‌برد (HSTS هم فعال است).

## اسکریپت چه کار می‌کند؟
| مرحله | توضیح |
|---|---|
| IIS | نصب IIS و **WebSocket Protocol** (منوی Blazor به آن نیاز دارد) |
| Hosting Bundle | نصب ASP.NET Core 10 (اول از داخل بسته، وگرنه دانلود از مایکروسافت با بررسی SHA-512) |
| SQL Server | پیدا کردن خودکار (`.\SQLEXPRESS` یا `.`)، ساخت دیتابیس `Haparoot` |
| فایل‌ها | `C:\Haparoot\site` و `C:\Haparoot\menu` (در زمان کپی، صفحه‌ی «داریم به‌روز می‌شیم» نمایش داده می‌شود) |
| IIS | سایت `Haparoot` و برنامه‌ی `/menu`، هر کدام با Application Pool جدا |
| تنظیمات و رمزها | به‌صورت Environment Variable روی Application Pool ذخیره می‌شوند و هیچ‌وقت داخل بسته یا گیت نیستند |
| دسترسی‌ها | سایت فقط در `C:\Haparoot\data` (عکس‌ها و کلیدها) و `logs` حق نوشتن دارد. منو فقط خواندن دیتابیس را دارد |
| سوپرادمین | در اولین اجرا ساخته می‌شود و رمزش بلافاصله از تنظیمات IIS پاک می‌شود |

لاگ هر اجرا در `C:\Haparoot\logs\install-*.log` ذخیره می‌شود. رمزها چون مخفی وارد می‌شوند در این لاگ نیستند.

## پیش‌نیاز: SQL Server
اگر اسکریپت SQL Server پیدا نکند متوقف می‌شود. **SQL Server 2022 Express** (رایگان) را نصب کنید و اسکریپت را دوباره اجرا کنید. کاربری که اسکریپت را اجرا می‌کند باید در SQL Server دسترسی sysadmin داشته باشد؛ کسی که SQL را نصب کرده معمولاً این دسترسی را دارد.

---

# نصب روی هاست Plesk (هاست ویندوز اشتراکی)

روی هاست اشتراکی IIS در اختیار خود Plesk است، پس به‌جای `Install-Haparoot.ps1` از این روش استفاده کنید:

1. **ساخت بسته:** `.\deploy\Build-PleskPackage.ps1`. خروجی: `artifacts\plesk-<تاریخ>\` شامل `site-part*.zip`، `menu-part*.zip` و `app_offline.htm` (هر zip زیر ۹ مگابایت است تا در File Manager آپلود شود).
2. **دیتابیس:** Plesk ← Databases ← Add Database، روی سرور **MS SQL**، با نام `alamehap_haparootdb` و کاربر `alamehap_hpapp`.
3. **فایل‌ها:** اول `app_offline.htm` را در `httpdocs` بگذارید. بعد `site-part*.zip` را آپلود کنید، Extract کنید و zip را پاک کنید.
4. **منو:** Plesk ← Virtual Directories ← Create Virtual Directory با نام `menu` و تیک **Create application**. داخلش `app_offline.htm` و `menu-part*.zip` را آپلود و Extract کنید.
5. **رمزها:** در `httpdocs/appsettings.Production.json` و `httpdocs/menu/appsettings.Production.json` جای `PUT_...` را پر کنید: رمز دیتابیس، سوپرادمین و SMS.ir.
6. **روشن کردن:** هر دو `app_offline.htm` را پاک کنید.
7. **بعد از اولین ورود سوپرادمین:** رمز سوپرادمین را از `appsettings.Production.json` پاک کنید.

> نکته: هر دو برنامه **out-of-process** اجرا می‌شوند، چون در Plesk سایت و `/menu` یک Application Pool مشترک دارند. IIS اجازه نمی‌دهد در یک Pool یک برنامه‌ی in-process و یک برنامه‌ی out-of-process کنار هم باشند (خطای 500.34).
>
> **به‌روزرسانی‌های بعدی:** اول `app_offline.htm` را بگذارید، zipها را با گزینه‌ی «Replace existing files» استخراج کنید و بعد `app_offline.htm` را پاک کنید. فایل‌های `appsettings.Production.json` روی سرور را بازنویسی نکنید؛ آن‌ها را از داخل zip حذف کنید یا موقع استخراج جایگزین نکنید.
