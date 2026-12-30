param([switch]$UnitOnly)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    & msbuild CampusEvents.sln /restore /p:Configuration=Release /verbosity:minimal
    if ($LASTEXITCODE) { throw 'MSBuild failed' }
    $arguments = @()
    if (!$UnitOnly) {
        & SqlLocalDB.exe start MSSQLLocalDB
        if ($LASTEXITCODE) { throw 'Cannot start LocalDB' }
        $arguments += '--sql'
    }
    & .\Tests\bin\Release\CampusEvents.Tests.exe @arguments
    if ($LASTEXITCODE) { throw 'Tests failed' }
} finally { Pop-Location }
