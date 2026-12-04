[CmdletBinding()]
param([switch]$SkipBuild, [switch]$EnableSeatHolds, [switch]$EnableSepayLive)

$ErrorActionPreference = 'Stop'
$opsCmsRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$opsPublicRoot = (Resolve-Path (Join-Path $opsCmsRoot '../ticket.source')).Path
$opsRuntime = Join-Path $PSScriptRoot '.runtime'
$opsConfig = Join-Path $PSScriptRoot 'Database/.runtime/database.settings.json'
$opsPublicState = Join-Path $opsRuntime 'operations-public-processes.json'
& python (Join-Path $PSScriptRoot 'Check-BookingReadiness.py') --vouchers --sepay-live *> $null
if ($LASTEXITCODE -ne 0) { throw 'Local booking dependencies are not ready for SePay.' }
. (Join-Path $PSScriptRoot 'LocalSepayEnvironment.ps1')
$opsSepay = Get-LocalSepayEnvironment -LocalDirectory $PSScriptRoot
& python (Join-Path $PSScriptRoot 'Database/local_db.py') status *> $null
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $opsConfig)) { throw 'Verified local DB/settings required.' }
$opsServices = @(@{Name='APIs.HomePage';Port=5614}, @{Name='WEB.Ticket';Port=5613})
foreach ($opsService in $opsServices) {
    $opsListener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $opsService.Port)
    try { $opsListener.Start() } finally { $opsListener.Stop() }
}
$opsSepayKeys = @('Ticket__Local__Sepay__AccountId','Ticket__Local__Sepay__VirtualAccountId','Ticket__Local__Sepay__Payee','Ticket__Local__Sepay__Token')
$opsEnvKeys = @('NUGET_PACKAGES','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ASPNETCORE_URLS','Ticket__Local__Enabled','Ticket__Local__DatabaseConfigPath','Ticket__Local__SeatHoldsEnabled','Ticket__Local__SepayLiveEnabled','Ticket__Local__VouchersEnabled','Ticket__Local__VnpayOfflineEnabled','Ticket__Local__VnpayAutoIssueEnabled') + $opsSepayKeys
$opsPrevious = @{}
foreach ($opsKey in $opsEnvKeys) { $opsPrevious[$opsKey] = [Environment]::GetEnvironmentVariable($opsKey,'Process') }
$opsStarted = @()
try {
    $env:NUGET_PACKAGES = 'C:/Users/lengo/.nuget/packages'
    if (!$SkipBuild) {
        foreach ($opsService in $opsServices) {
            $opsProject = Join-Path $opsPublicRoot ($opsService.Name + '/' + $opsService.Name + '.csproj')
            & dotnet build $opsProject --no-restore -c Debug -p:NuGetAudit=false -p:MetalamaRestoreSources=C:/Users/lengo/.nuget/packages --verbosity quiet *> (Join-Path $opsRuntime ('operations-public-build-' + $opsService.Name + '.log'))
            if ($LASTEXITCODE -ne 0) { throw ('Offline public build failed: ' + $opsService.Name) }
        }
    }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:Ticket__Local__Enabled = 'true'
    $env:Ticket__Local__SeatHoldsEnabled = 'true'
    $env:Ticket__Local__DatabaseConfigPath = $opsConfig
    $env:Ticket__Local__SepayLiveEnabled = 'true'
    $env:Ticket__Local__VouchersEnabled = 'true'
    $env:Ticket__Local__VnpayOfflineEnabled = 'false'
    $env:Ticket__Local__VnpayAutoIssueEnabled = 'false'
    Add-Type -AssemblyName System.Net.Http
    $opsHandler = [Net.Http.HttpClientHandler]::new()
    $opsHandler.UseProxy = $false
    $opsHandler.AllowAutoRedirect = $false
    $opsClient = [Net.Http.HttpClient]::new($opsHandler)
    $opsClient.Timeout = [TimeSpan]::FromSeconds(2)
    foreach ($opsService in $opsServices) {
        foreach ($opsKey in $opsSepayKeys) {
            $value = if ($opsService.Name -eq 'APIs.HomePage') { $opsSepay[$opsKey] } else { $null }
            [Environment]::SetEnvironmentVariable($opsKey, $value, 'Process')
        }
        $env:ASPNETCORE_URLS = 'http://localhost:' + $opsService.Port
        $opsExe = [IO.Path]::GetFullPath((Join-Path $opsPublicRoot ($opsService.Name + '/bin/Debug/net10.0/' + $opsService.Name + '.exe')))
        if (!(Test-Path -LiteralPath $opsExe)) { throw 'Public build output missing.' }
        $opsProcess = Start-Process -FilePath $opsExe -WorkingDirectory (Join-Path $opsPublicRoot $opsService.Name) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $opsRuntime ('operations-public-' + $opsService.Name + '.stdout.log')) -RedirectStandardError (Join-Path $opsRuntime ('operations-public-' + $opsService.Name + '.stderr.log'))
        $opsIdentity = Get-Process -Id $opsProcess.Id -ErrorAction Stop
        if ($opsIdentity.Path -ne $opsExe) { throw 'Unexpected public process path.' }
        $opsStarted += [pscustomobject]@{Name=$opsService.Name;ProcessId=$opsProcess.Id;ExecutablePath=$opsExe;StartTimeUtc=$opsIdentity.StartTime.ToUniversalTime().ToString('o');Port=$opsService.Port;SepayLiveEnabled=$true}
        $opsStarted | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 -LiteralPath $opsPublicState
        $opsDeadline = [DateTime]::UtcNow.AddSeconds(55)
        $opsHealthy = $false
        do {
            if ($opsProcess.HasExited) { throw 'Owned public process exited; inspect private runtime logs.' }
            try { $opsHealth = $opsClient.GetAsync('http://localhost:' + $opsService.Port + '/health').GetAwaiter().GetResult(); $opsHealthy = [int]$opsHealth.StatusCode -eq 200; $opsHealth.Dispose() } catch { }
            if (!$opsHealthy) { Start-Sleep -Milliseconds 300 }
        } while (!$opsHealthy -and [DateTime]::UtcNow -lt $opsDeadline)
        if (!$opsHealthy) { throw 'Public health deadline exceeded.' }
        Write-Output ($opsService.Name + ' local health PASS on ' + $opsService.Port)
    }
}
catch {
    foreach ($opsRecord in $opsStarted) {
        $opsActual = Get-Process -Id $opsRecord.ProcessId -ErrorAction SilentlyContinue
        if ($opsActual -and $opsActual.Path -eq $opsRecord.ExecutablePath -and $opsActual.StartTime.ToUniversalTime().Ticks -eq ([DateTime]::Parse($opsRecord.StartTimeUtc)).ToUniversalTime().Ticks) { Stop-Process -InputObject $opsActual }
    }
    throw
}
finally {
    if ($opsClient) { $opsClient.Dispose() }
    foreach ($opsKey in $opsEnvKeys) { [Environment]::SetEnvironmentVariable($opsKey,$opsPrevious[$opsKey],'Process') }
}
