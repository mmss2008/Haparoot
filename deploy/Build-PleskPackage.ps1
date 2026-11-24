<#
.SYNOPSIS
    Builds the Haparoot package for Plesk (Windows shared hosting). Run on the development PC.

.DESCRIPTION
    Output in artifacts\plesk-<date>\:
      site-partN.zip   -> extract into httpdocs
      menu-partN.zip   -> extract into httpdocs\menu (an IIS application)
      app_offline.htm  -> upload first, so the site does not start before its settings are filled in
    Each zip stays under -MaxPartMB so it can be uploaded through the Plesk File Manager.

    appsettings.Production.json files are included with PLACEHOLDERS for secrets
    (database password, SMS.ir key, first super admin). Fill them in on the server, in the
    Plesk File Manager editor; they never go into git.

    Differences from the IIS package: both apps run "outofprocess" because Plesk gives the
    site and /menu the same application pool, a pool can host only one in-process app, and
    IIS does not allow mixing in-process and out-of-process apps in one pool (HTTP 500.34).
#>
[CmdletBinding()]
param(
    [string]$DbServer = "185.252.30.43,2022",
    [string]$DbName = "alamehap_haparootdb",
    [string]$DbUser = "alamehap_hpapp",
    [int]$MaxPartMB = 9,
    [string]$OutDir = "",
    # Update of a running site: leave out appsettings.Production.json so the server's secrets are kept.
    [switch]$Update
)
# NOTE: keep this file ASCII-only. Windows PowerShell 5.1 reads BOM-less scripts in the ANSI code page,
# so Persian text typed into this file ends up garbled (mojibake) in the generated files.

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$repo = Split-Path $PSScriptRoot -Parent
if (-not $OutDir) { $OutDir = Join-Path $repo "artifacts" }
$stamp = Get-Date -Format "yyyyMMdd-HHmm"
$root = Join-Path $OutDir "plesk-$stamp"
$stage = Join-Path $root "_stage"
$utf8 = New-Object System.Text.UTF8Encoding($false)

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $dotnet) { $dotnet = "$env:ProgramFiles\dotnet\dotnet.exe" }

foreach ($app in @(@{ Project = "HaparootSpace"; Folder = "site" }, @{ Project = "HaparootSpaceMenu"; Folder = "menu" })) {
    Write-Host "==> Publishing $($app.Project)" -ForegroundColor Cyan
    & $dotnet publish (Join-Path $repo "$($app.Project)\$($app.Project).csproj") -c Release -r win-x64 --self-contained false `
        -p:SatelliteResourceLanguages=en -o (Join-Path $stage $app.Folder) --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $($app.Project)." }
    Remove-Item (Join-Path $stage "$($app.Folder)\appsettings.Development.json") -ErrorAction SilentlyContinue
}

# Both apps out-of-process: on Plesk the site and /menu share one app pool, and IIS refuses to mix
# an in-process app with an out-of-process one in the same pool (HTTP 500.34).
foreach ($folder in @("site", "menu")) {
    $config = Join-Path $stage "$folder\web.config"
    $xml = [IO.File]::ReadAllText($config)
    $xml = $xml -replace 'hostingModel="inprocess"', 'hostingModel="outofprocess"'
    [IO.File]::WriteAllText($config, $xml, $utf8)
}

# Random pepper for SMS login codes (a secret; it only lives in the server's settings file).
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$pepper = [Convert]::ToBase64String($bytes)

# Default super admin display name, as JSON \u escapes built from code points (keeps the script ASCII).
$adminNameJson = ((0x0645, 0x062F, 0x06CC, 0x0631, 0x0020, 0x0647, 0x067E, 0x0631, 0x0648, 0x062A) |
    ForEach-Object { [string][char]92 + ('u{0:x4}' -f $_) }) -join ''   # [char]92 = backslash

$connection = "Server=$DbServer;Database=$DbName;User Id=$DbUser;Password=PUT_DB_PASSWORD_HERE;TrustServerCertificate=True;Encrypt=True;MultipleActiveResultSets=False"

$siteSettings = @"
{
  "ConnectionStrings": {
    "Haparoot": "$connection"
  },
  "Database": {
    "Provider": "SqlServer",
    "MigrateOnStartup": true
  },
  "Site": {
    "MenuUrl": "/menu/"
  },
  "Otp": {
    "Pepper": "$pepper"
  },
  "Sms": {
    "Provider": "SmsIr",
    "ApiKey": "PUT_SMSIR_API_KEY_HERE",
    "TemplateId": 0,
    "ParameterName": "Code"
  },
  "Seed": {
    "DemoShopProducts": false,
    "SuperAdmin": {
      "Phone": "PUT_SUPERADMIN_MOBILE_09xxxxxxxxx",
      "Password": "PUT_SUPERADMIN_PASSWORD_MIN_10_CHARS",
      "Name": "$adminNameJson"
    }
  }
}
"@
[IO.File]::WriteAllText((Join-Path $stage "site\appsettings.Production.json"), $siteSettings, $utf8)

$menuSettings = @"
{
  "ConnectionStrings": {
    "Haparoot": "$connection"
  },
  "Database": {
    "Provider": "SqlServer"
  },
  "Menu": {
    "MainSiteUrl": "/"
  }
}
"@
[IO.File]::WriteAllText((Join-Path $stage "menu\appsettings.Production.json"), $menuSettings, $utf8)

if ($Update) {
    # The live server already has its own settings with the real secrets: never overwrite them.
    Remove-Item (Join-Path $stage "site\appsettings.Production.json"), (Join-Path $stage "menu\appsettings.Production.json")
    Write-Host "Update package: appsettings.Production.json is NOT included (server settings are kept)." -ForegroundColor Yellow
}

# Maintenance page shown while files are replaced (IIS serves app_offline.htm instead of the app).
$offline = '<!doctype html><html lang="fa" dir="rtl"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Haparoot</title><body style="font-family:Tahoma,sans-serif;text-align:center;padding:70px 20px;background:#FFF7EA;color:#1A1A1A"><div style="font-size:64px">&#x1F33C;</div><h1>&#x62F;&#x627;&#x631;&#x6CC;&#x645; &#x628;&#x647;&#x200C;&#x631;&#x648;&#x632; &#x645;&#x6CC;&#x200C;&#x634;&#x6CC;&#x645;</h1><p>&#x686;&#x646;&#x62F; &#x62F;&#x642;&#x6CC;&#x642;&#x647; &#x62F;&#x6CC;&#x6AF;&#x647; &#x628;&#x631;&#x645;&#x6CC;&#x200C;&#x6AF;&#x631;&#x62F;&#x6CC;&#x645;!</p></body></html>'
[IO.File]::WriteAllText((Join-Path $root "app_offline.htm"), $offline, $utf8)

# Split each app into zips below the size limit.
function New-Parts($folder, $prefix) {
    $files = Get-ChildItem $folder -Recurse -File | Sort-Object Length -Descending
    $limit = $MaxPartMB * 1MB
    $part = 0
    $zip = $null; $fs = $null
    foreach ($f in $files) {
        if ($null -eq $zip -or $fs.Length -gt ($limit - [Math]::Min($f.Length, $limit / 2))) {
            if ($zip) { $zip.Dispose(); $fs.Dispose() }
            $part++
            $path = Join-Path $root ("{0}-part{1}.zip" -f $prefix, $part)
            $fs = [IO.File]::Open($path, [IO.FileMode]::Create)
            $zip = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create, $true)
        }
        $rel = $f.FullName.Substring($folder.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $f.FullName, $rel, [IO.Compression.CompressionLevel]::Optimal)
        $fs.Flush()
    }
    if ($zip) { $zip.Dispose(); $fs.Dispose() }
}
New-Parts (Join-Path $stage "site") "site"
New-Parts (Join-Path $stage "menu") "menu"
Remove-Item $stage -Recurse -Force

Write-Host ""
Get-ChildItem $root | ForEach-Object { "{0,-22} {1,8:N1} MB" -f $_.Name, ($_.Length / 1MB) }
$tooBig = Get-ChildItem $root -Filter *.zip | Where-Object { $_.Length -gt $MaxPartMB * 1MB * 1.05 }
if ($tooBig) { Write-Warning ("Parts above the limit: " + ($tooBig.Name -join ", ")) }
Write-Host "Plesk package ready: $root" -ForegroundColor Green
