[CmdletBinding()]
param([string]$PackageCache = (Join-Path $env:USERPROFILE '.nuget/packages'))

$ErrorActionPreference = 'Stop'
$databaseRoot = (Resolve-Path -LiteralPath $PSScriptRoot).Path
$projectPath = Join-Path $databaseRoot 'ContractTests/ContractTests.csproj'
$runtimeRoot = Join-Path $databaseRoot '.runtime'

& python (Join-Path $databaseRoot 'local_db.py') status
if ($LASTEXITCODE -ne 0)
{
    throw 'The owned local database is not ready. Run local_db.py setup first.'
}

Push-Location $databaseRoot
try
{
    & python -m unittest test_local_guard -v
    if ($LASTEXITCODE -ne 0)
    {
        throw 'Local target guard tests failed.'
    }
    if (!(Test-Path -LiteralPath $PackageCache -PathType Container))
    {
        throw 'Supply -PackageCache with an existing local NuGet cache; this script does not download packages.'
    }
    $cachePath = (Resolve-Path -LiteralPath $PackageCache).Path
    # Resolve-Path also ensures the source is an existing local directory, not an HTTP feed.
    if ($cachePath.StartsWith('\\'))
    {
        throw 'A network package cache is not allowed.'
    }
    & dotnet restore $projectPath --configfile (Join-Path $databaseRoot 'NuGet.Config') --source $cachePath --packages (Join-Path $runtimeRoot 'nuget') -p:NuGetAudit=false --verbosity quiet
    if ($LASTEXITCODE -ne 0)
    {
        throw 'Offline package restore failed. No remote feed was used.'
    }
    & dotnet build $projectPath --no-restore --verbosity quiet -clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0)
    {
        throw 'The isolated contract test build failed.'
    }
    $output = & dotnet (Join-Path $databaseRoot 'ContractTests/bin/Debug/net10.0/ContractTests.dll') (Join-Path $runtimeRoot 'contract-test.json')
    if ($LASTEXITCODE -ne 0)
    {
        throw 'Database contract tests failed.'
    }
    # The existing helper writes an environment line for every instance; retain the actual result.
    $output | Where-Object { $_.StartsWith('{') } | Write-Output
}
finally
{
    Pop-Location
}
