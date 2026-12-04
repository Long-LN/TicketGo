[CmdletBinding()]
param([switch]$EnableSeatHolds)

$ErrorActionPreference = 'Stop'
$webLocalRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$webLocalCms = (Resolve-Path (Join-Path $webLocalRoot '../ticket.cms')).Path
$webLocalRuntime = Join-Path $webLocalCms 'Local/.runtime'
$webLocalState = Join-Path $webLocalRuntime 'operations-public-processes.json'
$webLocalConfig = Join-Path $webLocalCms 'Local/Database/.runtime/database.settings.json'
$webLocalRecords = ConvertFrom-Json -InputObject (Get-Content -LiteralPath $webLocalState -Raw)
$webLocalApi = $null
foreach ($webLocalRecord in $webLocalRecords) {
    if ($webLocalRecord.Name -eq 'APIs.HomePage') { $webLocalApi = $webLocalRecord }
    if ($webLocalRecord.Name -eq 'WEB.Ticket') {
        $webLocalPrevious = Get-Process -Id $webLocalRecord.ProcessId -ErrorAction SilentlyContinue
        if ($webLocalPrevious -and $webLocalPrevious.Path -eq $webLocalRecord.ExecutablePath -and
            $webLocalPrevious.StartTime.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.ffffff') -eq ([DateTime]::Parse($webLocalRecord.StartTimeUtc)).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.ffffff')) {
            throw 'The recorded web is still running. Verify its identity before stopping it for a build.'
        }
    }
}
if (!$webLocalApi) { throw 'A recorded public API is required; use the two-app launcher if both apps are stopped.' }
$webLocalSepayLive = $webLocalApi.SepayLiveEnabled -eq $true
if (!$webLocalSepayLive) {
    throw 'Start the recorded public API with SePay before restarting only the web.'
}
$webLocalApiProcess = Get-Process -Id $webLocalApi.ProcessId -ErrorAction Stop
$webLocalExpectedApi = Join-Path $webLocalRoot 'APIs.HomePage/bin/Debug/net10.0/APIs.HomePage.exe'
if ($webLocalApiProcess.Path -ne $webLocalExpectedApi -or $webLocalApiProcess.Path -ne $webLocalApi.ExecutablePath -or
    $webLocalApiProcess.StartTime.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.ffffff') -ne ([DateTime]::Parse($webLocalApi.StartTimeUtc)).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ss.ffffff')) {
    throw 'Public API identity does not match this workspace.'
}
& python (Join-Path $webLocalCms 'Local/Database/local_db.py') status *> $null
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $webLocalConfig)) { throw 'Verified local database/settings are required.' }
$webLocalPort = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 5613)
try { $webLocalPort.Start() } finally { $webLocalPort.Stop() }
Add-Type -AssemblyName System.Net.Http
$webLocalHandler = [Net.Http.HttpClientHandler]::new()
$webLocalHandler.UseProxy = $false
$webLocalHandler.AllowAutoRedirect = $false
$webLocalClient = [Net.Http.HttpClient]::new($webLocalHandler)
$webLocalClient.Timeout = [TimeSpan]::FromSeconds(2)
$webLocalEnv = @{}
$webLocalValues = @{
    ASPNETCORE_ENVIRONMENT = 'Development'; DOTNET_ENVIRONMENT = 'Development'
    Ticket__Local__Enabled = 'true'; Ticket__Local__DatabaseConfigPath = $webLocalConfig
    Ticket__Local__SeatHoldsEnabled = 'true'
    ASPNETCORE_URLS = 'http://localhost:5613'; NUGET_PACKAGES = 'C:/Users/lengo/.nuget/packages'
}
if ($webLocalSepayLive) {
    $webLocalValues.Ticket__Local__SepayLiveEnabled = 'true'
    $webLocalValues.Ticket__Local__VouchersEnabled = 'true'
    $webLocalValues.Ticket__Local__VnpayOfflineEnabled = 'false'
    $webLocalValues.Ticket__Local__VnpayAutoIssueEnabled = 'false'
    $webLocalValues.Ticket__Local__Sepay__AccountId = $null
    $webLocalValues.Ticket__Local__Sepay__VirtualAccountId = $null
    $webLocalValues.Ticket__Local__Sepay__Payee = $null
    $webLocalValues.Ticket__Local__Sepay__Token = $null
}
try {
    $webLocalApiHealth = $webLocalClient.GetAsync('http://localhost:5614/health').GetAwaiter().GetResult()
    if ([int]$webLocalApiHealth.StatusCode -ne 200) { throw 'The recorded local API is not healthy.' }
    $webLocalApiHealth.Dispose()
    foreach ($webLocalKey in $webLocalValues.Keys) {
        $webLocalEnv[$webLocalKey] = [Environment]::GetEnvironmentVariable($webLocalKey, 'Process')
        [Environment]::SetEnvironmentVariable($webLocalKey, $webLocalValues[$webLocalKey], 'Process')
    }
    $webLocalExe = Join-Path $webLocalRoot 'WEB.Ticket/bin/Debug/net10.0/WEB.Ticket.exe'
    if (!(Test-Path -LiteralPath $webLocalExe)) { throw 'Build the web before starting it.' }
    $webLocalStamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
    $webLocalProcess = Start-Process -FilePath $webLocalExe -WorkingDirectory (Join-Path $webLocalRoot 'WEB.Ticket') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $webLocalRuntime ('web-local-' + $webLocalStamp + '.stdout.log')) -RedirectStandardError (Join-Path $webLocalRuntime ('web-local-' + $webLocalStamp + '.stderr.log'))
    $webLocalNew = [pscustomobject]@{Name='WEB.Ticket'; ProcessId=$webLocalProcess.Id; ExecutablePath=$webLocalProcess.Path; StartTimeUtc=$webLocalProcess.StartTime.ToUniversalTime().ToString('o'); Port=5613; SepayLiveEnabled=$webLocalSepayLive}
    if ($webLocalNew.ExecutablePath -ne $webLocalExe) { throw 'Unexpected web executable path.' }
    @($webLocalApi, $webLocalNew) | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $webLocalState -Encoding UTF8
    $webLocalDeadline = [DateTime]::UtcNow.AddSeconds(55)
    do {
        $webLocalProcess.Refresh()
        if ($webLocalProcess.HasExited) { throw 'New web exited; inspect private runtime logs.' }
        try {
            $webLocalHealth = $webLocalClient.GetAsync('http://localhost:5613/health').GetAwaiter().GetResult()
            $webLocalHealthy = [int]$webLocalHealth.StatusCode -eq 200
            $webLocalHealth.Dispose()
        } catch { $webLocalHealthy = $false }
        if (!$webLocalHealthy) { Start-Sleep -Milliseconds 300 }
    } while (!$webLocalHealthy -and [DateTime]::UtcNow -lt $webLocalDeadline)
    if (!$webLocalHealthy) { throw 'New web did not become healthy; verify its recorded identity before stopping it.' }
    Write-Output ('WEB.Ticket local health PASS on 5613, PID ' + $webLocalProcess.Id + '; API kept.')
}
finally {
    $webLocalClient.Dispose()
    foreach ($webLocalKey in $webLocalEnv.Keys) { [Environment]::SetEnvironmentVariable($webLocalKey, $webLocalEnv[$webLocalKey], 'Process') }
}
