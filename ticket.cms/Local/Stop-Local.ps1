[CmdletBinding()]
param([switch]$Infrastructure)

$ErrorActionPreference = 'Stop'
if ($Infrastructure) {
    if ($env:DOCKER_HOST -and !$env:DOCKER_HOST.StartsWith('npipe://')) { throw 'A remote Docker host is not allowed.' }
    $dockerEndpoint = & docker context inspect --format '{{.Endpoints.docker.Host}}'
    if ($LASTEXITCODE -ne 0 -or !$dockerEndpoint.StartsWith('npipe://')) { throw 'A local Docker Desktop named-pipe endpoint is required.' }
}
$statePath = Join-Path $PSScriptRoot '.runtime\processes.json'
if (Test-Path -LiteralPath $statePath) {
    $services = ConvertFrom-Json -InputObject (Get-Content -LiteralPath $statePath -Raw)
    $services = @($services)
    [array]::Reverse($services)
    foreach ($service in $services) {
        $process = Get-Process -Id $service.Id -ErrorAction SilentlyContinue
        # A PID can be reused. Stop only processes created by Start-Local with the same path and start time.
        if ($process -and $process.Path -eq $service.Executable -and $process.StartTime.ToUniversalTime().ToString('o') -eq $service.StartedUtc) {
            Stop-Process -Id $process.Id
            if (!$process.WaitForExit(10000)) { throw ('Process did not stop: ' + $service.Name) }
            Write-Host ('Stopped ' + $service.Name)
        }
    }
    Remove-Item -LiteralPath $statePath
}
if ($Infrastructure) {
    & docker compose -f (Join-Path $PSScriptRoot 'compose.yaml') down
    if ($LASTEXITCODE -ne 0) { throw 'Could not stop local infrastructure.' }
}
