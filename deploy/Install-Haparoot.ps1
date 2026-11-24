#Requires -RunAsAdministrator
#Requires -PSEdition Desktop
<#
.SYNOPSIS
    Installs or updates the Haparoot website (MVC site + Blazor cafe menu) on Windows Server / IIS.

.DESCRIPTION
    Run this from the unzipped deployment package (the folder that contains .\site and .\menu),
    in an elevated Windows PowerShell 5.1 window. It is safe to run again: a re-run updates the
    files and keeps existing settings and secrets.

    What it does:
      1. Checks / installs the IIS features (incl. WebSocket Protocol for the Blazor menu).
      2. Checks / installs the ASP.NET Core 10 Hosting Bundle.
      3. Finds SQL Server, creates the database and gives the IIS app pools access.
      4. Copies the site to <InstallRoot>\site and the menu to <InstallRoot>\menu.
      5. Creates app pools "Haparoot" and "HaparootMenu", the IIS site and the /menu application.
      6. Stores settings and secrets as app-pool environment variables (never in the package).
      7. Optionally creates the first super admin and an HTTPS binding.

.EXAMPLE
    # Only report what is installed on this server; change nothing:
    .\Install-Haparoot.ps1 -CheckOnly

.EXAMPLE
    # First install, with a domain, the first super admin and SMS.ir:
    .\Install-Haparoot.ps1 -Domain haparoot.ir -SuperAdminPhone 09121234567 -SmsTemplateId 123456

.EXAMPLE
    # Update to a new package later (settings are kept):
    .\Install-Haparoot.ps1 -Domain haparoot.ir
#>
[CmdletBinding()]
param(
    # Host name for the IIS binding, e.g. haparoot.ir. Empty = answer on every host name of this port.
    [string]$Domain = "",
    [int]$Port = 80,
    [string]$InstallRoot = "C:\Haparoot",
    # SQL Server instance, e.g. ".\SQLEXPRESS" or ".". Empty = auto-detect on this machine.
    [string]$SqlServer = "",
    [string]$Database = "Haparoot",
    # First install only: mobile number of the first super admin (the password is asked securely).
    [string]$SuperAdminPhone = "",
    [string]$SuperAdminName = "Haparoot Admin",
    # SMS.ir verify template id. The API key is asked securely when this is given.
    [string]$SmsTemplateId = "",
    # Name of the variable inside the SMS.ir template, e.g. Code or CODE.
    [string]$SmsParameterName = "Code",
    # Thumbprint of a certificate in LocalMachine\My for an HTTPS binding on 443.
    [string]$CertThumbprint = "",
    [switch]$CheckOnly
)

$ErrorActionPreference = "Stop"
$PackageRoot = $PSScriptRoot
$SitePool = "Haparoot"
$MenuPool = "HaparootMenu"
$SiteName = "Haparoot"

function Step($text) { Write-Host ""; Write-Host "==> $text" -ForegroundColor Cyan }
function Ok($text) { Write-Host "    [ok] $text" -ForegroundColor Green }
function Warn($text) { Write-Host "    [!]  $text" -ForegroundColor Yellow }
function Fail($text) { Write-Host "    [x]  $text" -ForegroundColor Red; throw $text }

function Read-Secret($prompt) {
    $secure = Read-Host -Prompt $prompt -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
}

function New-RandomSecret([int]$bytes = 48) {
    $buffer = New-Object byte[] $bytes
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buffer)
    return [Convert]::ToBase64String($buffer)
}

# ---------------------------------------------------------------- input checks
if ($Database -notmatch '^[A-Za-z0-9_]{1,64}$') { Fail "Database name may only contain letters, digits and _." }
if ($Domain -and $Domain -notmatch '^[A-Za-z0-9.-]{1,253}$') { Fail "Domain looks wrong: $Domain" }
if ($SuperAdminPhone -and $SuperAdminPhone -notmatch '^09\d{9}$') { Fail "SuperAdminPhone must look like 09121234567." }
if ($SmsTemplateId -and $SmsTemplateId -notmatch '^\d{1,12}$') { Fail "SmsTemplateId must be a number." }
if ($SmsParameterName -notmatch '^[A-Za-z0-9_]{1,40}$') { Fail "SmsParameterName may only contain letters, digits and _." }

$logDir = Join-Path $InstallRoot "logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
Start-Transcript -Path (Join-Path $logDir ("install-{0:yyyyMMdd-HHmmss}.log" -f (Get-Date))) | Out-Null

try {
    # ============================================================ 1. IIS
    Step "IIS"
    $features = @("Web-Server", "Web-WebServer", "Web-Common-Http", "Web-Default-Doc", "Web-Static-Content",
                  "Web-Http-Errors", "Web-Http-Logging", "Web-Request-Monitor", "Web-Filtering",
                  "Web-Stat-Compression", "Web-Dyn-Compression", "Web-WebSockets", "Web-Mgmt-Console")
    $isServer = [bool](Get-Command Install-WindowsFeature -ErrorAction SilentlyContinue)
    if ($isServer) {
        $missing = @(Get-WindowsFeature -Name $features | Where-Object { -not $_.Installed } | ForEach-Object { $_.Name })
        if ($missing.Count -eq 0) { Ok "IIS and WebSocket Protocol are installed." }
        elseif ($CheckOnly) { Warn ("Missing IIS features: " + ($missing -join ", ")) }
        else {
            Write-Host "    installing: $($missing -join ', ')"
            $result = Install-WindowsFeature -Name $missing
            if (-not $result.Success) { Fail "Installing IIS features failed." }
            if ($result.RestartNeeded -eq "Yes") { Warn "Windows asks for a restart after the IIS install. Restart, then run this script again." }
            Ok "IIS features installed."
        }
    }
    else {
        $clientFeatures = @("IIS-WebServerRole", "IIS-WebServer", "IIS-WebSockets", "IIS-StaticContent", "IIS-DefaultDocument",
                            "IIS-HttpErrors", "IIS-RequestFiltering", "IIS-HttpCompressionStatic", "IIS-ManagementConsole")
        $missing = @($clientFeatures | Where-Object { (Get-WindowsOptionalFeature -Online -FeatureName $_).State -ne "Enabled" })
        if ($missing.Count -eq 0) { Ok "IIS and WebSocket Protocol are installed." }
        elseif ($CheckOnly) { Warn ("Missing IIS features: " + ($missing -join ", ")) }
        else {
            Enable-WindowsOptionalFeature -Online -FeatureName $missing -All -NoRestart | Out-Null
            Ok "IIS features installed."
        }
    }

    # ============================================================ 2. Hosting Bundle
    Step "ASP.NET Core 10 Hosting Bundle"
    $ancm = Test-Path "HKLM:\SOFTWARE\Microsoft\IIS Extensions\IIS AspNetCore Module V2"
    $runtimeDir = "$env:ProgramFiles\dotnet\shared\Microsoft.AspNetCore.App"
    $runtime10 = @(Get-ChildItem $runtimeDir -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like "10.*" })
    if ($ancm -and $runtime10.Count -gt 0) {
        Ok ("Installed (ASP.NET Core " + ($runtime10 | Sort-Object Name | Select-Object -Last 1).Name + ").")
    }
    elseif ($CheckOnly) { Warn "Not installed." }
    else {
        $bundle = Get-ChildItem $PackageRoot -Filter "dotnet-hosting-10.*-win.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $bundle) {
            Write-Host "    no installer in the package; trying to download it from Microsoft..."
            try {
                [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
                $meta = Invoke-RestMethod "https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json" -UseBasicParsing
                $latest = $meta.releases | Where-Object { $_.'aspnetcore-runtime' } | Select-Object -First 1
                $file = $latest.'aspnetcore-runtime'.files | Where-Object { $_.name -eq "dotnet-hosting-win.exe" } | Select-Object -First 1
                $target = Join-Path $PackageRoot ("dotnet-hosting-{0}-win.exe" -f $latest.'aspnetcore-runtime'.version)
                Invoke-WebRequest $file.url -OutFile $target -UseBasicParsing
                $hash = (Get-FileHash $target -Algorithm SHA512).Hash
                if ($hash -ne $file.hash.ToUpperInvariant()) { Remove-Item $target; Fail "Downloaded Hosting Bundle failed its SHA-512 check." }
                $bundle = Get-Item $target
            }
            catch {
                Fail ("Could not download the Hosting Bundle (" + $_.Exception.Message + "). Download 'ASP.NET Core 10 Hosting Bundle' on another PC, put the .exe next to this script and run it again.")
            }
        }
        Write-Host "    installing $($bundle.Name) ..."
        $p = Start-Process $bundle.FullName -ArgumentList "/install", "/quiet", "/norestart" -Wait -PassThru
        if ($p.ExitCode -notin 0, 3010) { Fail "Hosting Bundle installer returned exit code $($p.ExitCode)." }
        net stop was /y | Out-Null
        net start w3svc | Out-Null
        Ok "Hosting Bundle installed and IIS restarted."
    }

    # ============================================================ 3. SQL Server (detect)
    Step "SQL Server"
    if (-not $SqlServer) {
        if (Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue) { $SqlServer = ".\SQLEXPRESS" }
        elseif (Get-Service -Name 'MSSQLSERVER' -ErrorAction SilentlyContinue) { $SqlServer = "." }
        else {
            $named = Get-Service -Name 'MSSQL$*' -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($named) { $SqlServer = ".\" + $named.Name.Substring(6) }
        }
    }
    if (-not $SqlServer) {
        if ($CheckOnly) { Warn "No SQL Server found on this machine." }
        else { Fail "No SQL Server found. Install SQL Server (Express is enough), then run this script again, or pass -SqlServer." }
    }
    else { Ok "Using SQL Server instance '$SqlServer'." }

    if ($CheckOnly) {
        Step "Check finished (nothing was changed)."
        return
    }

    # ============================================================ 4. Files
    Step "Files"
    $siteDir = Join-Path $InstallRoot "site"
    $menuDir = Join-Path $InstallRoot "menu"
    $dataDir = Join-Path $InstallRoot "data"
    $uploadsDir = Join-Path $dataDir "uploads"
    $keysDir = Join-Path $dataDir "keys"
    foreach ($d in @($siteDir, $menuDir, $uploadsDir, $keysDir)) { New-Item -ItemType Directory -Force -Path $d | Out-Null }

    foreach ($src in @("site", "menu")) {
        if (-not (Test-Path (Join-Path $PackageRoot "$src\web.config"))) { Fail "The package folder '$src' is missing. Run the script from the unzipped package." }
    }

    # Take the apps offline while files are replaced (IIS shows a maintenance page).
    $offline = "<!doctype html><html lang=`"fa`" dir=`"rtl`"><meta charset=`"utf-8`"><title>Haparoot</title><body style=`"font-family:Tahoma;text-align:center;padding:60px;background:#FFF7EA`"><h1>&#x62F;&#x627;&#x631;&#x6CC;&#x645; &#x628;&#x647;&#x200C;&#x631;&#x648;&#x632; &#x645;&#x6CC;&#x200C;&#x634;&#x6CC;&#x645; &#x1F33C;</h1></body></html>"
    foreach ($d in @($siteDir, $menuDir)) {
        if (Test-Path (Join-Path $d "web.config")) { Set-Content -Path (Join-Path $d "app_offline.htm") -Value $offline -Encoding UTF8 }
    }
    Start-Sleep -Seconds 3

    robocopy (Join-Path $PackageRoot "site") $siteDir /MIR /XF app_offline.htm /XD logs /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Fail "Copying the site failed (robocopy $LASTEXITCODE)." }
    robocopy (Join-Path $PackageRoot "menu") $menuDir /MIR /XF app_offline.htm /XD logs /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Fail "Copying the menu failed (robocopy $LASTEXITCODE)." }
    $global:LASTEXITCODE = 0
    Ok "Copied to $InstallRoot"

    # ============================================================ 5. IIS site, app pools, settings
    Step "IIS site and application pools"
    Add-Type -Path "$env:windir\System32\inetsrv\Microsoft.Web.Administration.dll"
    $sm = New-Object Microsoft.Web.Administration.ServerManager

    function Get-OrAddPool($name) {
        $pool = $sm.ApplicationPools[$name]
        if (-not $pool) { $pool = $sm.ApplicationPools.Add($name) }
        $pool.ManagedRuntimeVersion = ""
        $pool.ManagedPipelineMode = "Integrated"
        $pool.ProcessModel.IdentityType = "ApplicationPoolIdentity"
        $pool.ProcessModel.LoadUserProfile = $true      # needed to encrypt the login-cookie keys (DPAPI)
        $pool.ProcessModel.IdleTimeout = [TimeSpan]::Zero
        $pool.StartMode = "AlwaysRunning"
        return $pool
    }

    function Set-PoolEnv($pool, [hashtable]$values) {
        $envs = $pool.GetCollection("environmentVariables")
        foreach ($key in $values.Keys) {
            $existing = $envs | Where-Object { $_["name"] -eq $key }
            foreach ($e in @($existing)) { if ($e) { $envs.Remove($e) } }
            if ($null -ne $values[$key]) {
                $el = $envs.CreateElement("add")
                $el["name"] = $key
                $el["value"] = [string]$values[$key]
                $envs.Add($el) | Out-Null
            }
        }
    }

    function Get-PoolEnv($pool, $key) {
        $e = $pool.GetCollection("environmentVariables") | Where-Object { $_["name"] -eq $key } | Select-Object -First 1
        if ($e) { return [string]$e["value"] }
        return $null
    }

    $sitePoolObj = Get-OrAddPool $SitePool
    $menuPoolObj = Get-OrAddPool $MenuPool

    $connection = "Server=$SqlServer;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=False"
    $pepper = Get-PoolEnv $sitePoolObj "Otp__Pepper"
    if (-not $pepper) { $pepper = New-RandomSecret }

    Set-PoolEnv $sitePoolObj @{
        "ASPNETCORE_ENVIRONMENT"     = "Production"
        "ConnectionStrings__Haparoot" = $connection
        "Database__Provider"          = "SqlServer"
        "Uploads__Path"               = $uploadsDir
        "DataProtection__KeysPath"    = $keysDir
        "Site__MenuUrl"               = "/menu/"
        "Otp__Pepper"                 = $pepper
        "Seed__DemoShopProducts"      = "false"
    }
    Set-PoolEnv $menuPoolObj @{
        "ASPNETCORE_ENVIRONMENT"      = "Production"
        "ConnectionStrings__Haparoot" = $connection
        "Database__Provider"          = "SqlServer"
        "Menu__MainSiteUrl"           = "/"
    }

    if ($SmsTemplateId) {
        $smsKey = Read-Secret "SMS.ir API key (input is hidden)"
        if (-not $smsKey) { Fail "The SMS.ir API key is empty." }
        Set-PoolEnv $sitePoolObj @{
            "Sms__Provider"      = "SmsIr"
            "Sms__ApiKey"        = $smsKey
            "Sms__TemplateId"    = $SmsTemplateId
            "Sms__ParameterName" = $SmsParameterName
        }
        Ok "SMS.ir configured (template $SmsTemplateId, parameter '$SmsParameterName')."
    }
    elseif (-not (Get-PoolEnv $sitePoolObj "Sms__Provider")) {
        Warn "No SMS provider set yet: customer SMS login stays off until you run again with -SmsTemplateId."
    }

    # Site + /menu application
    $bindingInfo = "*:{0}:{1}" -f $Port, $Domain
    $site = $sm.Sites[$SiteName]
    if (-not $site) {
        foreach ($other in $sm.Sites) {
            foreach ($b in $other.Bindings) {
                if ($b.Protocol -eq "http" -and $b.BindingInformation -eq $bindingInfo) {
                    Fail "Site '$($other.Name)' already uses $bindingInfo. Pass -Domain (or -Port), or stop that site."
                }
            }
        }
        $site = $sm.Sites.Add($SiteName, "http", $bindingInfo, $siteDir)
    }
    $site.Applications["/"].ApplicationPoolName = $SitePool
    $site.Applications["/"].VirtualDirectories["/"].PhysicalPath = $siteDir
    if (-not ($site.Bindings | Where-Object { $_.Protocol -eq "http" -and $_.BindingInformation -eq $bindingInfo })) {
        $site.Bindings.Add($bindingInfo, "http") | Out-Null
    }
    $menuApp = $site.Applications["/menu"]
    if (-not $menuApp) { $menuApp = $site.Applications.Add("/menu", $menuDir) }
    $menuApp.ApplicationPoolName = $MenuPool
    $menuApp.VirtualDirectories["/"].PhysicalPath = $menuDir

    if ($CertThumbprint) {
        $thumb = $CertThumbprint -replace '\s', ''
        $cert = Get-Item "Cert:\LocalMachine\My\$thumb" -ErrorAction SilentlyContinue
        if (-not $cert) { Fail "Certificate $thumb was not found in LocalMachine\My." }
        $httpsInfo = "*:443:{0}" -f $Domain
        $https = $site.Bindings | Where-Object { $_.Protocol -eq "https" -and $_.BindingInformation -eq $httpsInfo } | Select-Object -First 1
        if ($https) { $site.Bindings.Remove($https) }
        $https = $site.Bindings.Add($httpsInfo, $cert.GetCertHash(), "My")
        if ($Domain) { $https.SetAttributeValue("sslFlags", 1) }   # SNI
        Ok "HTTPS binding on 443 with certificate $($cert.Subject)."
    }

    $sm.CommitChanges()
    Ok "Site '$SiteName' ($bindingInfo) with application /menu."

    # ============================================================ 6. Folder permissions
    Step "Folder permissions"
    $siteId = "IIS AppPool\$SitePool"
    $menuId = "IIS AppPool\$MenuPool"
    icacls $InstallRoot /grant "${siteId}:(OI)(CI)RX" "${menuId}:(OI)(CI)RX" /T /C /Q | Out-Null
    icacls $dataDir /grant "${siteId}:(OI)(CI)M" /T /C /Q | Out-Null
    icacls $logDir /grant "${siteId}:(OI)(CI)M" "${menuId}:(OI)(CI)M" /T /C /Q | Out-Null
    $global:LASTEXITCODE = 0
    Ok "The site can write only to $dataDir and $logDir."

    # ============================================================ 7. Database + logins
    Step "Database"
    $sql = @"
IF DB_ID(N'$Database') IS NULL CREATE DATABASE [$Database];
IF SUSER_ID(N'$siteId') IS NULL CREATE LOGIN [$siteId] FROM WINDOWS;
IF SUSER_ID(N'$menuId') IS NULL CREATE LOGIN [$menuId] FROM WINDOWS;
"@
    $sqlDb = @"
IF USER_ID(N'$siteId') IS NULL CREATE USER [$siteId] FOR LOGIN [$siteId];
IF USER_ID(N'$menuId') IS NULL CREATE USER [$menuId] FOR LOGIN [$menuId];
ALTER ROLE db_owner ADD MEMBER [$siteId];
ALTER ROLE db_datareader ADD MEMBER [$menuId];
"@
    function Invoke-Sql($db, $text) {
        $cn = New-Object System.Data.SqlClient.SqlConnection("Server=$SqlServer;Database=$db;Integrated Security=True;TrustServerCertificate=True")
        $cn.Open()
        try { $cmd = $cn.CreateCommand(); $cmd.CommandText = $text; $cmd.CommandTimeout = 120; $cmd.ExecuteNonQuery() | Out-Null }
        finally { $cn.Close() }
    }
    try {
        Invoke-Sql "master" $sql
        Invoke-Sql $Database $sqlDb
    }
    catch {
        Fail ("SQL setup failed: " + $_.Exception.Message + " (run this script as a Windows user that is sysadmin in SQL Server)")
    }
    Ok "Database '$Database': the site can change it (migrations), the menu can only read it."

    # ============================================================ 8. Firewall
    Step "Firewall"
    foreach ($p in @($Port) + $(if ($CertThumbprint) { @(443) } else { @() })) {
        $ruleName = "Haparoot HTTP $p"
        if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $p -Action Allow | Out-Null
        }
    }
    Ok "Inbound TCP $Port$(if ($CertThumbprint) { ' and 443' }) allowed."

    # ============================================================ 9. Start + first super admin
    Step "Starting"
    foreach ($d in @($siteDir, $menuDir)) { Remove-Item (Join-Path $d "app_offline.htm") -ErrorAction SilentlyContinue }

    $sm = New-Object Microsoft.Web.Administration.ServerManager
    $sitePoolObj = $sm.ApplicationPools[$SitePool]
    $seeding = $false
    if ($SuperAdminPhone) {
        $pw1 = Read-Secret "Password for the first super admin (min 10 characters, hidden)"
        $pw2 = Read-Secret "Repeat the password"
        if ($pw1 -ne $pw2) { Fail "The passwords do not match." }
        if ($pw1.Length -lt 10) { Fail "The password must be at least 10 characters." }
        Set-PoolEnv $sitePoolObj @{
            "Seed__SuperAdmin__Phone"    = $SuperAdminPhone
            "Seed__SuperAdmin__Password" = $pw1
            "Seed__SuperAdmin__Name"     = $SuperAdminName
        }
        $sm.CommitChanges()
        $seeding = $true
    }

    foreach ($name in @($SitePool, $MenuPool)) {
        $pool = $sm.ApplicationPools[$name]
        if ($pool.State -eq "Started") { $pool.Recycle() | Out-Null } else { $pool.Start() | Out-Null }
    }

    $hostHeader = if ($Domain) { $Domain } else { "localhost" }
    $base = "http://localhost:$Port"

    # Status code of a local request (no redirects followed; 3xx = redirect to HTTPS = alive).
    function Get-Status($url) {
        try {
            $req = [Net.HttpWebRequest]::Create($url)
            $req.Host = $hostHeader
            $req.AllowAutoRedirect = $false
            $req.Timeout = 60000
            $res = $req.GetResponse()
            $code = [int]$res.StatusCode
            $res.Close()
            return $code
        }
        catch [Net.WebException] {
            if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }
            return 0
        }
    }
    $alive = @(200, 301, 302, 307, 308)

    # The first request starts the site, which applies database migrations (and creates the super admin).
    $siteCode = 0
    for ($i = 0; $i -lt 30 -and $siteCode -notin $alive; $i++) {
        Start-Sleep -Seconds 3
        $siteCode = Get-Status "$base/"
    }

    if ($seeding) {
        # Remove the super admin password from IIS right after the first start.
        $sm = New-Object Microsoft.Web.Administration.ServerManager
        Set-PoolEnv $sm.ApplicationPools[$SitePool] @{
            "Seed__SuperAdmin__Phone"    = $null
            "Seed__SuperAdmin__Password" = $null
            "Seed__SuperAdmin__Name"     = $null
        }
        $sm.CommitChanges()   # changing the pool settings restarts it
        $pw1 = $null; $pw2 = $null
        if ($siteCode -in $alive) {
            Ok "Super admin set up for $SuperAdminPhone (skipped if one already existed). The password is no longer stored in IIS."
        }
        else {
            Warn "The site did not start, so the super admin may not exist yet. Fix the error and run again with -SuperAdminPhone."
        }
        Start-Sleep -Seconds 3
        [void](Get-Status "$base/")
    }

    if ($siteCode -in $alive) { Ok "Main site answers on $base (Host: $hostHeader, HTTP $siteCode)." }
    else { Warn "The main site did not answer (HTTP $siteCode). Check the Windows Event Viewer (Application log) and $InstallRoot\logs." }

    $menuCode = Get-Status "$base/menu/"
    if ($menuCode -in $alive) { Ok "Cafe menu answers on $base/menu/ (HTTP $menuCode)." }
    else { Warn "The cafe menu did not answer (HTTP $menuCode)." }

    Step "Done"
    Write-Host "    Site:   http://$hostHeader$(if ($Port -ne 80) { ":$Port" })/"
    Write-Host "    Menu:   http://$hostHeader$(if ($Port -ne 80) { ":$Port" })/menu/"
    Write-Host "    Staff:  /staff/login"
    if (-not $CertThumbprint) { Warn "No HTTPS yet. Get a certificate (e.g. win-acme / Let's Encrypt) and run again with -CertThumbprint." }
}
finally {
    Stop-Transcript | Out-Null
}
