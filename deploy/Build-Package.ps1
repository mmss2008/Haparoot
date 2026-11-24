<#
.SYNOPSIS
    Builds the deployment package (zip) for the Haparoot server. Run on the development PC.

.DESCRIPTION
    Publishes the MVC site and the Blazor menu in Release mode and zips them together with
    Install-Haparoot.ps1 and the server guide. Copy the zip to the server, unzip it and run
    Install-Haparoot.ps1 there.

.PARAMETER IncludeHostingBundle
    Also downloads the official ASP.NET Core 10 Hosting Bundle installer (about 100 MB, from
    Microsoft, SHA-512 checked) into the package, for servers that cannot download it themselves.

.EXAMPLE
    .\deploy\Build-Package.ps1
    .\deploy\Build-Package.ps1 -IncludeHostingBundle
#>
[CmdletBinding()]
param(
    [switch]$IncludeHostingBundle,
    [string]$OutDir = ""
)

$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent
if (-not $OutDir) { $OutDir = Join-Path $repo "artifacts" }
$stamp = Get-Date -Format "yyyyMMdd-HHmm"
$stage = Join-Path $OutDir "HaparootPackage-$stamp"
$zip = "$stage.zip"

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $dotnet) { $dotnet = "$env:ProgramFiles\dotnet\dotnet.exe" }
if (-not (Test-Path $dotnet)) { throw "The .NET SDK was not found." }

New-Item -ItemType Directory -Force -Path $stage | Out-Null

foreach ($app in @(@{ Project = "HaparootSpace"; Folder = "site" }, @{ Project = "HaparootSpaceMenu"; Folder = "menu" })) {
    Write-Host "==> Publishing $($app.Project)" -ForegroundColor Cyan
    # win-x64 + framework-dependent: only the Windows native files, and the runtime comes from the Hosting Bundle.
    & $dotnet publish (Join-Path $repo "$($app.Project)\$($app.Project).csproj") -c Release -r win-x64 --self-contained false `
        -p:SatelliteResourceLanguages=en -o (Join-Path $stage $app.Folder) --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $($app.Project)." }
    # Development settings (SQLite path, demo data) never go to the server.
    Remove-Item (Join-Path $stage "$($app.Folder)\appsettings.Development.json") -ErrorAction SilentlyContinue
}

Copy-Item (Join-Path $PSScriptRoot "Install-Haparoot.ps1") $stage
Copy-Item (Join-Path $PSScriptRoot "README.md") (Join-Path $stage "README.md")

if ($IncludeHostingBundle) {
    Write-Host "==> Downloading the ASP.NET Core 10 Hosting Bundle" -ForegroundColor Cyan
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $meta = Invoke-RestMethod "https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json" -UseBasicParsing
    $latest = $meta.releases | Where-Object { $_.'aspnetcore-runtime' } | Select-Object -First 1
    $file = $latest.'aspnetcore-runtime'.files | Where-Object { $_.name -eq "dotnet-hosting-win.exe" } | Select-Object -First 1
    $target = Join-Path $stage ("dotnet-hosting-{0}-win.exe" -f $latest.'aspnetcore-runtime'.version)
    Invoke-WebRequest $file.url -OutFile $target -UseBasicParsing
    if ((Get-FileHash $target -Algorithm SHA512).Hash -ne $file.hash.ToUpperInvariant()) {
        Remove-Item $target
        throw "The Hosting Bundle download failed its SHA-512 check."
    }
}

if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
$size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host ""
Write-Host "Package ready: $zip ($size MB)" -ForegroundColor Green
