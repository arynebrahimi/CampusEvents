param([int]$Port=51682)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$hostExe = Join-Path $env:ProgramFiles 'IIS Express\iisexpress.exe'
if (!(Test-Path $hostExe)) { $hostExe = Join-Path ${env:ProgramFiles(x86)} 'IIS Express\iisexpress.exe' }
if (!(Test-Path $hostExe)) { throw 'Install IIS Express first.' }
if (!(Test-Path "$root\Web\bin\CampusEvents.Web.dll")) { throw 'Run scripts/test.ps1 first.' }
if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) { throw 'Port in use. Choose another -Port.' }
$oldDb = $env:CAMPUS_DB
$oldDemo = $env:CAMPUS_DEMO
$db = 'CampusRecording_' + [guid]::NewGuid().ToString('N')
$server = $null
Push-Location $PSScriptRoot
try {
    & npm.cmd install --no-save --no-package-lock --ignore-scripts playwright@1.56.1
    if ($LASTEXITCODE) { throw 'Install Node.js and verify npm access.' }
    & .\node_modules\.bin\playwright.cmd install chromium
    if ($LASTEXITCODE) { throw 'Cannot install Chromium.' }
    $env:CAMPUS_DB = "Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Initial Catalog=$db"
    $env:CAMPUS_DEMO = '1'
    $server = Start-Process -FilePath $hostExe -ArgumentList "/path:`"$root\Web`" /port:$Port /clr:v4.0" -PassThru -NoNewWindow
    $url = "http://localhost:$Port/Default.aspx"
    for ($i=0; $i -lt 30; $i++) {
        if ($server.HasExited) { throw 'IIS Express stopped.' }
        try { Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 90 | Out-Null; break }
        catch { if ($_.Exception.Response -or $i -eq 29) { throw }; Start-Sleep 1 }
    }
    & node demo.cjs $url
    if ($LASTEXITCODE) { throw 'Browser smoke test failed.' }
} finally {
    if ($server -and !$server.HasExited) { Stop-Process -Id $server.Id -Force; $server.WaitForExit() }
    $env:CAMPUS_DB = $oldDb
    $env:CAMPUS_DEMO = $oldDemo
    Pop-Location
    if (Get-Command sqlcmd.exe -ErrorAction SilentlyContinue) {
        & sqlcmd.exe -S '(localdb)\MSSQLLocalDB' -E -C -Q "IF DB_ID('$db') IS NOT NULL DROP DATABASE [$db]"
    } else { Write-Host "Temporary demo database: $db" }
}
