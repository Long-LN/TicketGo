[CmdletBinding()]
param([switch]$SkipBuild, [string]$PackageCache = (Join-Path $env:USERPROFILE '.nuget/packages'))

$ErrorActionPreference = 'Stop'
$cmsRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$publicRoot = (Resolve-Path (Join-Path $cmsRoot '..\ticket.source')).Path
$databaseRoot = Join-Path $PSScriptRoot 'Database'
& python (Join-Path $databaseRoot 'local_db.py') settings
if ($LASTEXITCODE -ne 0) { throw 'The verified P2 local database through migrations 017/019 is required. Inspect Local/Database/local_db.py status and missing migrations; do not replay setup against user data.' }
$databaseConfigPath = Join-Path $databaseRoot '.runtime/database.settings.json'
# Docker context metadata is local; refuse a remote engine before compose can change anything.
if ($env:DOCKER_HOST -and !$env:DOCKER_HOST.StartsWith('npipe://')) { throw 'A remote Docker host is not allowed.' }
$dockerEndpoint = & docker context inspect --format '{{.Endpoints.docker.Host}}'
if ($LASTEXITCODE -ne 0 -or !$dockerEndpoint.StartsWith('npipe://')) { throw 'A local Docker Desktop named-pipe endpoint is required.' }
$runtimeRoot = Join-Path $PSScriptRoot '.runtime'
$statePath = Join-Path $runtimeRoot 'processes.json'
New-Item -ItemType Directory -Path $runtimeRoot -Force | Out-Null

$services = @(
    @{ Name = 'APIs.CDN'; Root = $cmsRoot; Port = 5612 },
    @{ Name = 'APIs.Admin'; Root = $cmsRoot; Port = 5611 },
    @{ Name = 'CMS'; Root = $cmsRoot; Port = 5610 },
    @{ Name = 'APIs.HomePage'; Root = $publicRoot; Port = 5614 },
    @{ Name = 'SignalRHub.Ticket'; Root = $publicRoot; Port = 5615 },
    @{ Name = 'WEB.Ticket'; Root = $publicRoot; Port = 5613 },
    @{ Name = 'APIs.AppCheckIn'; Root = $publicRoot; Port = 5616 },
    @{ Name = 'WEB.CheckIn'; Root = $publicRoot; Port = 5617 }
)

if (Test-Path -LiteralPath $statePath) {
    $previous = ConvertFrom-Json -InputObject (Get-Content -LiteralPath $statePath -Raw)
    $previous = @($previous)
    foreach ($saved in $previous) {
        $existing = Get-Process -Id $saved.Id -ErrorAction SilentlyContinue
        if ($existing -and $existing.StartTime.ToUniversalTime().ToString('o') -eq $saved.StartedUtc) {
            throw 'Local services are already running. Run Stop-Local.ps1 first.'
        }
    }
}

# Reserve separate ports so the existing Aspire session is never stopped implicitly.
foreach ($service in $services) {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $service.Port)
    try { $listener.Start() }
    finally { $listener.Stop() }
}

& docker compose -f (Join-Path $PSScriptRoot 'compose.yaml') up -d --pull never
if ($LASTEXITCODE -ne 0) { throw 'Docker is unavailable. Start Docker Desktop, then retry.' }
& docker compose -f (Join-Path $PSScriptRoot 'compose.yaml') wait storage-init
if ($LASTEXITCODE -ne 0) { throw 'Local media bucket initialization failed.' }
& docker compose -f (Join-Path $PSScriptRoot 'compose.yaml') exec -T redis redis-cli ping
if ($LASTEXITCODE -ne 0) { throw 'Local Redis is unavailable.' }
& python (Join-Path $PSScriptRoot 'Check-Readiness.py') --seed-media
if ($LASTEXITCODE -ne 0) { throw 'Local DB/Redis/S3 readiness failed. Inspect Local/.runtime/readiness.json; applications were not started.' }

if (!$SkipBuild) {
    if (!(Test-Path -LiteralPath $PackageCache -PathType Container)) { throw 'An existing local NuGet cache is required; Internet restore is disabled.' }
    $packageCachePath = (Resolve-Path -LiteralPath $PackageCache).Path
    if ($packageCachePath.StartsWith('\\')) { throw 'A network NuGet cache is not allowed.' }
    foreach ($service in $services) {
        Push-Location $service.Root
        try {
            $project = Join-Path $service.Name ($service.Name + '.csproj')
            & dotnet restore $project --configfile (Join-Path $databaseRoot 'NuGet.Config') --source $packageCachePath --packages (Join-Path $databaseRoot '.runtime/nuget') -p:NuGetAudit=false --verbosity quiet
            if ($LASTEXITCODE -ne 0) { throw ('Offline restore failed: ' + $service.Name) }
            & dotnet build $project --no-restore -c Debug --verbosity quiet -clp:ErrorsOnly
            if ($LASTEXITCODE -ne 0) { throw ('Build failed: ' + $service.Name) }
        }
        finally { Pop-Location }
    }
}

& python (Join-Path $PSScriptRoot 'Check-BookingReadiness.py') --vouchers --sepay-live *> $null
if ($LASTEXITCODE -ne 0) { throw 'Local booking dependencies are not ready for SePay.' }
. (Join-Path $PSScriptRoot 'LocalSepayEnvironment.ps1')
$sepayEnvironment = Get-LocalSepayEnvironment -LocalDirectory $PSScriptRoot
$paymentKeys = @('Ticket__Local__SeatHoldsEnabled','Ticket__Local__VouchersEnabled','Ticket__Local__SepayLiveEnabled','Ticket__Local__VnpayOfflineEnabled','Ticket__Local__VnpayAutoIssueEnabled')
$oldEnvironment = @{}
foreach ($key in @('ASPNETCORE_ENVIRONMENT', 'DOTNET_ENVIRONMENT', 'Ticket__Local__Enabled', 'Ticket__Local__DatabaseConfigPath', 'ASPNETCORE_URLS') + $paymentKeys + @($sepayEnvironment.Keys)) {
    $oldEnvironment[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
}
$started = @()
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:Ticket__Local__Enabled = 'true'
    $env:Ticket__Local__DatabaseConfigPath = $databaseConfigPath
    foreach ($service in $services) {
        $env:ASPNETCORE_URLS = 'http://localhost:' + $service.Port
        $isPublicBooking = ($service.Name -in @('APIs.HomePage','WEB.Ticket')).ToString().ToLowerInvariant()
        $env:Ticket__Local__SeatHoldsEnabled = $isPublicBooking
        $env:Ticket__Local__VouchersEnabled = $isPublicBooking
        $env:Ticket__Local__SepayLiveEnabled = $isPublicBooking
        $env:Ticket__Local__VnpayOfflineEnabled = 'false'
        $env:Ticket__Local__VnpayAutoIssueEnabled = 'false'
        foreach ($key in $sepayEnvironment.Keys) {
            $value = if ($service.Name -eq 'APIs.HomePage') { $sepayEnvironment[$key] } else { $null }
            [Environment]::SetEnvironmentVariable($key, $value, 'Process')
        }
        $executable = Join-Path $service.Root ($service.Name + '\bin\Debug\net10.0\' + $service.Name + '.exe')
        if (!(Test-Path -LiteralPath $executable)) { throw ('Missing build output: ' + $service.Name) }
        $process = Start-Process -FilePath $executable -WorkingDirectory (Join-Path $service.Root $service.Name) -WindowStyle Hidden -PassThru `
            -RedirectStandardOutput (Join-Path $runtimeRoot ($service.Name + '.stdout.log')) `
            -RedirectStandardError (Join-Path $runtimeRoot ($service.Name + '.stderr.log'))
        $started += [pscustomobject]@{ Name = $service.Name; Id = $process.Id; StartedUtc = $process.StartTime.ToUniversalTime().ToString('o'); Executable = $executable; Port = $service.Port }
        $started | ConvertTo-Json | Set-Content -LiteralPath $statePath -Encoding UTF8

        $ready = $false
        $deadline = [DateTime]::UtcNow.AddSeconds(90)
        while ([DateTime]::UtcNow -lt $deadline) {
            $process.Refresh()
            if ($process.HasExited) { throw ($service.Name + ' exited. Inspect Local/.runtime logs.') }
            try {
                $health = Invoke-WebRequest -Uri ('http://localhost:' + $service.Port + '/health') -UseBasicParsing -TimeoutSec 2
                if ($health.StatusCode -eq 200) { $ready = $true; break }
            }
            catch { Start-Sleep -Milliseconds 500 }
        }
        if (!$ready) { throw ($service.Name + ' did not become healthy. Inspect Local/.runtime logs.') }
        Write-Host ($service.Name + ' ready: http://localhost:' + $service.Port)
    }
}
catch {
    & (Join-Path $PSScriptRoot 'Stop-Local.ps1')
    throw
}
finally {
    foreach ($key in $oldEnvironment.Keys) { [Environment]::SetEnvironmentVariable($key, $oldEnvironment[$key], 'Process') }
}
Write-Host 'Local stack ready. Public checkout uses live VietQR.'
