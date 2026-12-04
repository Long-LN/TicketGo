[CmdletBinding()]
param([switch]$SkipBuild, [string]$PackageCache = (Join-Path $env:USERPROFILE '.nuget/packages'))

$ErrorActionPreference = 'Stop'
$cmsRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$databaseRoot = Join-Path $PSScriptRoot 'Database'
$appHost = Join-Path $cmsRoot 'AspireApp/AspireApp.AppHost/AspireApp.AppHost.csproj'

# Start the existing instance only. Setup and migration are separate, reviewed actions.
if (!(Test-Path -LiteralPath (Join-Path $databaseRoot '.runtime/credentials.json')) -or
    !(Test-Path -LiteralPath (Join-Path $databaseRoot '.runtime/data/mysql') -PathType Container)) {
    throw 'An initialized workspace database is required; this launcher will not initialize or migrate data.'
}
& python (Join-Path $databaseRoot 'local_db.py') start
if ($LASTEXITCODE -ne 0) { throw 'The workspace MySQL instance could not start.' }
& python (Join-Path $databaseRoot 'local_db.py') settings
if ($LASTEXITCODE -ne 0) { throw 'Verified local database settings are required.' }
& python (Join-Path $PSScriptRoot 'Check-Readiness.py')
if ($LASTEXITCODE -ne 0) { throw 'Local DB/Redis/storage readiness failed. Inspect Local/.runtime/readiness.json.' }

if (!(Test-Path -LiteralPath $PackageCache -PathType Container)) {
    throw 'An existing local NuGet cache is required; no packages will be downloaded.'
}
$packageCachePath = (Resolve-Path -LiteralPath $PackageCache).Path
if ($packageCachePath.StartsWith('\\')) { throw 'A network package cache is not allowed.' }
$oldPackages = [Environment]::GetEnvironmentVariable('NUGET_PACKAGES', 'Process')
Push-Location $cmsRoot
try {
    $env:NUGET_PACKAGES = $packageCachePath
    if (!$SkipBuild) {
        & dotnet restore $appHost --configfile (Join-Path $databaseRoot 'NuGet.Config') --source $packageCachePath --packages (Join-Path $databaseRoot '.runtime/nuget') -p:NuGetAudit=false --verbosity quiet
        if ($LASTEXITCODE -ne 0) { throw 'Offline AppHost restore failed.' }
        & dotnet build $appHost --no-restore -c Debug --verbosity quiet -clp:ErrorsOnly
        if ($LASTEXITCODE -ne 0) { throw 'Local Aspire build failed.' }
    }
    & dotnet run --project $appHost -c Debug --no-build --no-restore --launch-profile local
    if ($LASTEXITCODE -ne 0) { throw 'Local Aspire exited with an error.' }
}
finally {
    Pop-Location
    [Environment]::SetEnvironmentVariable('NUGET_PACKAGES', $oldPackages, 'Process')
}
