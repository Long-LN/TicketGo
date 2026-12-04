[CmdletBinding()]
param([string]$PackageCache = (Join-Path $env:USERPROFILE ".nuget/packages"),[switch]$SkipBuild,[switch]$EnableVnpayOffline,[switch]$EnableVnpayAutoIssue,[switch]$EnableVouchers,[switch]$EnableSepayLive)

$ErrorActionPreference = 'Stop'
if ($EnableVnpayOffline -or $EnableVnpayAutoIssue) {
    throw 'TicketGo checkout requires live VietQR.'
}
$journeyCmsRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$journeyWebRoot = (Resolve-Path (Join-Path $journeyCmsRoot '../ticket.source')).Path
$journeyRuntime = Join-Path $PSScriptRoot '.runtime'
$journeyConfig = Join-Path $PSScriptRoot 'Database/.runtime/database.settings.json'
$journeyState = Join-Path $journeyRuntime 'booking-processes.json'
& python (Join-Path $PSScriptRoot 'Database/local_db.py') status *> $null
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $journeyConfig)) { throw 'Verified existing local database/settings required.' }
& python (Join-Path $PSScriptRoot 'Check-BookingReadiness.py') --vouchers --sepay-live *> $null
if ($LASTEXITCODE -ne 0) { throw 'Local DB/Redis/storage and booking versions21-23/routines required; no migration or Docker reset/start is attempted.' }
$journeyServices = @(
    @{Name='APIs.CDN';Root=$journeyCmsRoot;Port=5612},
    @{Name='APIs.Admin';Root=$journeyCmsRoot;Port=5611},
    @{Name='CMS';Root=$journeyCmsRoot;Port=5610},
    @{Name='APIs.HomePage';Root=$journeyWebRoot;Port=5614},
    @{Name='WEB.Ticket';Root=$journeyWebRoot;Port=5613},
    @{Name='APIs.AppCheckIn';Root=$journeyWebRoot;Port=5616},
    @{Name='WEB.CheckIn';Root=$journeyWebRoot;Port=5617}
)
foreach ($journeyService in $journeyServices) {
    $journeyListener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $journeyService.Port)
    try { $journeyListener.Start() } finally { $journeyListener.Stop() }
}
# This launcher only starts stopped apps. It never stops or adopts a process by name.
$sepayKeys = @('Ticket__Local__Sepay__AccountId','Ticket__Local__Sepay__VirtualAccountId','Ticket__Local__Sepay__Payee','Ticket__Local__Sepay__Token')
$journeyKeys = @('NUGET_PACKAGES','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ASPNETCORE_URLS','Ticket__Local__Enabled','Ticket__Local__DatabaseConfigPath','Ticket__Local__SeatHoldsEnabled','Ticket__Local__GateEnabled','Ticket__Local__OperationsClockEnabled','Ticket__Local__VnpayOfflineEnabled','Ticket__Local__VnpayAutoIssueEnabled','Ticket__Local__VouchersEnabled','Ticket__Local__SepayLiveEnabled') + $sepayKeys
. (Join-Path $PSScriptRoot 'LocalSepayEnvironment.ps1')
$sepayEnvironment = Get-LocalSepayEnvironment -LocalDirectory $PSScriptRoot
$journeyPrevious = @{}
foreach ($journeyKey in $journeyKeys) { $journeyPrevious[$journeyKey] = [Environment]::GetEnvironmentVariable($journeyKey,'Process') }
$journeyStarted = @()
try {
    $env:NUGET_PACKAGES=$PackageCache
    if (!$SkipBuild) {
        foreach ($journeyService in $journeyServices) {
            & dotnet build (Join-Path $journeyService.Root ($journeyService.Name+'/'+$journeyService.Name+'.csproj')) --no-restore -c Debug -p:NuGetAudit=false "-p:MetalamaRestoreSources=$PackageCache" --verbosity quiet -clp:ErrorsOnly *> (Join-Path $journeyRuntime ('booking-build-'+$journeyService.Name+'.log'))
            if ($LASTEXITCODE -ne 0) { throw ('Offline build failed: '+$journeyService.Name) }
        }
    }
    $env:ASPNETCORE_ENVIRONMENT='Development'; $env:DOTNET_ENVIRONMENT='Development'
    $env:Ticket__Local__Enabled='true'; $env:Ticket__Local__DatabaseConfigPath=$journeyConfig
    Add-Type -AssemblyName System.Net.Http
    $journeyHandler=[Net.Http.HttpClientHandler]::new(); $journeyHandler.UseProxy=$false; $journeyHandler.AllowAutoRedirect=$false
    $journeyClient=[Net.Http.HttpClient]::new($journeyHandler); $journeyClient.Timeout=[TimeSpan]::FromSeconds(2)
    foreach ($journeyService in $journeyServices) {
        $env:ASPNETCORE_URLS='http://localhost:'+$journeyService.Port
        $env:Ticket__Local__VnpayOfflineEnabled='false'
        $env:Ticket__Local__VnpayAutoIssueEnabled='false'
        $env:Ticket__Local__VouchersEnabled=($journeyService.Name -in @('APIs.HomePage','WEB.Ticket')).ToString().ToLowerInvariant()
        $env:Ticket__Local__SepayLiveEnabled=($journeyService.Name -in @('APIs.HomePage','WEB.Ticket')).ToString().ToLowerInvariant()
        foreach ($sepayKey in $sepayKeys) {
            $setting = if ($journeyService.Name -eq 'APIs.HomePage') { $sepayEnvironment[$sepayKey] } else { $null }
            [Environment]::SetEnvironmentVariable($sepayKey,$setting,'Process')
        }
        $env:Ticket__Local__SeatHoldsEnabled=($journeyService.Name -in @('APIs.HomePage','WEB.Ticket')).ToString().ToLowerInvariant()
        $env:Ticket__Local__GateEnabled=($journeyService.Name -in @('APIs.AppCheckIn','WEB.CheckIn')).ToString().ToLowerInvariant()
        $env:Ticket__Local__OperationsClockEnabled=($journeyService.Name -eq 'APIs.Admin').ToString().ToLowerInvariant()
        $journeyExe=[IO.Path]::GetFullPath((Join-Path $journeyService.Root ($journeyService.Name+'/bin/Debug/net10.0/'+$journeyService.Name+'.exe')))
        if (!(Test-Path -LiteralPath $journeyExe)) { throw 'Required build output missing.' }
        $journeyProcess=Start-Process -FilePath $journeyExe -WorkingDirectory (Join-Path $journeyService.Root $journeyService.Name) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $journeyRuntime ('booking-'+$journeyService.Name+'.stdout.log')) -RedirectStandardError (Join-Path $journeyRuntime ('booking-'+$journeyService.Name+'.stderr.log'))
        for ($journeyTry=0; $journeyTry -lt 20; $journeyTry++) {
            $journeyActual=Get-Process -Id $journeyProcess.Id -ErrorAction Stop
            if ($journeyActual.Path) { break }
            Start-Sleep -Milliseconds 100
        }
        if ($journeyActual.Path -ne $journeyExe) { throw 'Unexpected started process path.' }
        $journeyStarted += [pscustomobject]@{Name=$journeyService.Name;ProcessId=$journeyActual.Id;ExecutablePath=$journeyExe;StartTimeUtc=$journeyActual.StartTime.ToUniversalTime().ToString('o');Port=$journeyService.Port;SepayLiveEnabled=($env:Ticket__Local__SepayLiveEnabled -eq 'true')}
        $journeyStarted | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $journeyState -Encoding UTF8
        $journeyDeadline=[DateTime]::UtcNow.AddSeconds(55); $journeyReady=$false
        do {
            $journeyProcess.Refresh()
            if ($journeyProcess.HasExited) { throw ('Owned application exited: '+$journeyService.Name) }
            try { $journeyResponse=$journeyClient.GetAsync('http://localhost:'+$journeyService.Port+'/health').GetAwaiter().GetResult(); $journeyReady=[int]$journeyResponse.StatusCode -eq 200; $journeyResponse.Dispose() } catch { }
            if (!$journeyReady) { Start-Sleep -Milliseconds 300 }
        } while (!$journeyReady -and [DateTime]::UtcNow -lt $journeyDeadline)
        if (!$journeyReady) { throw ('Health deadline exceeded: '+$journeyService.Name) }
        Write-Output ($journeyService.Name+' local health PASS on '+$journeyService.Port)
    }
    # Keep the existing public restart tooling pointed at verified current identities.
    @($journeyStarted | Where-Object { $_.Name -in @('APIs.HomePage','WEB.Ticket') }) | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $journeyRuntime 'operations-public-processes.json') -Encoding UTF8
}
finally {
    if ($journeyClient) { $journeyClient.Dispose() }
    foreach ($journeyKey in $journeyKeys) { [Environment]::SetEnvironmentVariable($journeyKey,$journeyPrevious[$journeyKey],'Process') }
}
