param(
    [string]$Server = ".\SQLEXPRESS"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$sqlcmd = (Get-Command sqlcmd -ErrorAction SilentlyContinue).Source
if (-not $sqlcmd) {
    $candidate = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\sqlcmd.exe"
    if (Test-Path $candidate) { $sqlcmd = $candidate } else { throw "Không tìm thấy sqlcmd. Hãy cài SQL Server Command Line Utilities." }
}

$scripts = @(
    "00_CreateDatabase.sql",
    "01_Schema.sql",
    "02_Views.sql",
    "03_StoredProcedures.sql",
    "04_SeedData.sql"
)

Write-Host "==> Khoi tao CSDL GymProDB tren server '$Server'..." -ForegroundColor Cyan
foreach ($file in $scripts) {
    $path = Join-Path $root "Database\$file"
    Write-Host "  - Dang chay $file"
    & $sqlcmd -S $Server -E -C -b -I -f 65001 -i $path
    if ($LASTEXITCODE -ne 0) {
        throw "Loi khi chay $file (sqlcmd exit code $LASTEXITCODE)."
    }
}

Write-Host "==> Hoan tat. CSDL GymProDB da san sang." -ForegroundColor Green
