[CmdletBinding()]
param([switch]$SkipBuild, [string]$PackageCache = 'C:/Users/lengo/.nuget/packages')

$ErrorActionPreference = 'Stop'
$opsRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$opsRuntime = Join-Path $PSScriptRoot '.runtime'
$opsStateFile = Join-Path $opsRuntime 'aspire-local-process.json'
$opsState = Get-Content -Encoding UTF8 -LiteralPath $opsStateFile | ConvertFrom-Json
$opsAppHostPath = [IO.Path]::GetFullPath((Join-Path $opsRoot 'AspireApp/AspireApp.AppHost/bin/Debug/net10.0/AspireApp.AppHost.exe'))
$opsHost = @($opsState.Resources | Where-Object { $_.ExecutablePath -eq $opsAppHostPath })
if ($opsHost.Count -ne 1) { throw 'Exactly one recorded workspace AppHost is required.' }

function Get-VerifiedOperationsProcess($record, [bool]$allowExiting = $false) {
    $target = Get-CimInstance Win32_Process -Filter ('ProcessId=' + [int]$record.ProcessId)
    if ($null -eq $target) { return $null }
    # CIM can briefly retain a terminating process after its executable path disappears.
    # Keep waiting for that exact creation time; this branch never authorizes Stop-Process.
    if ($allowExiting -and [string]::IsNullOrEmpty($target.ExecutablePath) -and
        $target.CreationDate.ToUniversalTime().Ticks -eq ([DateTime]::Parse($record.StartTimeUtc).ToUniversalTime().Ticks)) {
        return $target
    }
    if (!$record.ExecutablePath.StartsWith($opsRoot + '\', [StringComparison]::OrdinalIgnoreCase) -or
        $target.ExecutablePath -ne $record.ExecutablePath -or
        $target.CreationDate.ToUniversalTime().Ticks -ne ([DateTime]::Parse($record.StartTimeUtc).ToUniversalTime().Ticks)) {
        throw 'Recorded operation process identity changed; refusing stop.'
    }
    return $target
}

$opsActualHost = Get-VerifiedOperationsProcess $opsHost[0]
if ($null -ne $opsActualHost) { Stop-Process -Id $opsActualHost.ProcessId }
Write-Output 'Stopped the verified workspace AppHost; preserving DB/Redis/storage.'
$opsStopDeadline = [DateTime]::UtcNow.AddSeconds(15)
do {
    $opsRemaining = @($opsState.Resources | Where-Object { $null -ne (Get-VerifiedOperationsProcess $_ $true) })
    if ($opsRemaining.Count -eq 0) { break }
    Start-Sleep -Milliseconds 250
} while ([DateTime]::UtcNow -lt $opsStopDeadline)
foreach ($opsResource in $opsRemaining) {
    $opsActual = Get-VerifiedOperationsProcess $opsResource
    if ($null -ne $opsActual) { Stop-Process -Id $opsActual.ProcessId }
}
$opsState.State = 'STOPPED_FOR_OPERATIONS_BUILD'
$opsState | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 -LiteralPath $opsStateFile

Push-Location $opsRoot
try {
    $env:NUGET_PACKAGES = (Resolve-Path -LiteralPath $PackageCache).Path
    if (!$SkipBuild) {
        & dotnet build AspireApp/AspireApp.AppHost/AspireApp.AppHost.csproj --no-restore -c Debug -p:NuGetAudit=false ('-p:MetalamaRestoreSources=' + $env:NUGET_PACKAGES) --verbosity quiet -clp:ErrorsOnly *> (Join-Path $opsRuntime 'operations-build.log')
        if ($LASTEXITCODE -ne 0) { throw 'Operations build failed. Inspect operations-build.log; runtime remains stopped.' }
        Write-Output 'Offline operations build succeeded.'
    }
    $opsLauncher = Start-Process -FilePath 'C:/Windows/System32/WindowsPowerShell/v1.0/powershell.exe' -WindowStyle Hidden -PassThru `
        -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'Start-AspireLocal.ps1'), '-SkipBuild', '-PackageCache', $env:NUGET_PACKAGES) `
        -RedirectStandardOutput (Join-Path $opsRuntime 'operations-aspire-start.log') -RedirectStandardError (Join-Path $opsRuntime 'operations-aspire-error.log')
    Write-Output ('Started local launcher ' + $opsLauncher.Id + '; waiting for three health endpoints.')
    Add-Type -AssemblyName System.Net.Http
    $opsHandler = [System.Net.Http.HttpClientHandler]::new()
    $opsHandler.UseProxy = $false
    $opsHandler.AllowAutoRedirect = $false
    $opsClient = [System.Net.Http.HttpClient]::new($opsHandler)
    $opsClient.Timeout = [TimeSpan]::FromSeconds(2)
    try {
        $opsReady = $false
        $opsDeadline = [DateTime]::UtcNow.AddSeconds(90)
        do {
            if ($opsLauncher.HasExited) { throw 'The local launcher exited before readiness; inspect its private runtime logs.' }
            $opsReady = $true
            foreach ($opsPort in @(5610, 5611, 5612)) {
                try {
                    $opsResponse = $opsClient.GetAsync('http://127.0.0.1:' + $opsPort + '/health').GetAwaiter().GetResult()
                    if ([int]$opsResponse.StatusCode -ne 200) { $opsReady = $false }
                    $opsResponse.Dispose()
                } catch { $opsReady = $false }
            }
            if ($opsReady) { break }
            Start-Sleep -Milliseconds 300
        } while ([DateTime]::UtcNow -lt $opsDeadline)
        if (!$opsReady) { throw 'Operation runtime health timed out; retain launcher identity and inspect logs.' }
    } finally { $opsClient.Dispose(); $opsHandler.Dispose() }
    $opsNames = @('AspireApp.AppHost.exe', 'APIs.Admin.exe', 'APIs.CDN.exe', 'CMS.exe')
    $opsResources = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -in $opsNames -and $_.ExecutablePath.StartsWith($opsRoot + '\', [StringComparison]::OrdinalIgnoreCase) -and $_.CreationDate.ToUniversalTime() -ge $opsLauncher.StartTime.ToUniversalTime() } | ForEach-Object {
        [ordered]@{ ProcessId = $_.ProcessId; ExecutablePath = $_.ExecutablePath; StartTimeUtc = $_.CreationDate.ToUniversalTime().ToString('o') }
    })
    if ($opsResources.Count -ne 4) { throw 'Exactly four new owned resources are required before publishing runtime state.' }
    $opsPublished = [ordered]@{ State = 'RUNNING'; Purpose = 'DEC-A23 operations'; RecordedAtUtc = [DateTime]::UtcNow.ToString('o'); Launcher = [ordered]@{ ProcessId = $opsLauncher.Id; StartTimeUtc = $opsLauncher.StartTime.ToUniversalTime().ToString('o'); ExecutablePath = $opsLauncher.Path }; Resources = $opsResources }
    $opsPublished | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 -LiteralPath $opsStateFile
    Write-Output 'PASS: three local health endpoints and four new owned resource identities published.'
} finally { Pop-Location }
