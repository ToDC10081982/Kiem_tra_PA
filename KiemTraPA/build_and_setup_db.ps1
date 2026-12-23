# ============================================================
#  build_and_setup_db.ps1 - Chay bang PowerShell THUONG, KHONG CAN
#  quyen Administrator. Chay SAU KHI install_prerequisites.ps1 da
#  xong (can co Visual Studio Build Tools + LocalDB da cai).
#
#  Lam 3 viec:
#   1. Tim MSBuild (qua vswhere.exe - khong phu thuoc duong dan cai dat
#      cu the cua tung may).
#   2. Tai nuget.exe (neu chua co), restore package, build solution.
#   3. Tao database "KiemTraPA" tren LocalDB rieng cua may nay, chay
#      du script trong database\ theo thu tu, sua Web.config tro ve
#      database vua tao.
#
#  CHI CAN CHAY FILE NAY 1 LAN TREN MOI MAY (chay lai cung khong hai -
#  cac buoc deu kiem tra truoc khi lam, khong lam trung).
# ============================================================
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host "=== Buoc 1/3: Tim MSBuild ===" -ForegroundColor Cyan
$vswhere = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) {
    Write-Host "[LOI] Khong tim thay vswhere.exe - chua cai Visual Studio Build Tools." -ForegroundColor Red
    Write-Host "Chay install_prerequisites.ps1 (voi quyen Administrator) truoc." -ForegroundColor Red
    exit 1
}
$msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
if (-not $msbuild -or -not (Test-Path $msbuild)) {
    Write-Host "[LOI] Khong tim thay MSBuild.exe. Kiem tra lai workload 'ASP.NET and web development' da cai dung chua." -ForegroundColor Red
    exit 1
}
Write-Host "MSBuild: $msbuild" -ForegroundColor Green

Write-Host "=== Buoc 2/3: Tai NuGet, restore package, build ===" -ForegroundColor Cyan
$nugetDir = "$env:LOCALAPPDATA\KiemTraPA-tools"
$nugetExe = Join-Path $nugetDir "nuget.exe"
if (-not (Test-Path $nugetExe)) {
    New-Item -ItemType Directory -Force -Path $nugetDir | Out-Null
    Invoke-WebRequest -Uri "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe" -OutFile $nugetExe
}
& $nugetExe restore "$root\KiemTraPA.sln"

& $msbuild "$root\KiemTraPA.sln" /p:Configuration=Debug /m /v:minimal
if ($LASTEXITCODE -ne 0) {
    Write-Host "[LOI] Build loi - xem log phia tren, chup lai gui cho nguoi phu trach." -ForegroundColor Red
    exit 1
}
Write-Host "Build thanh cong." -ForegroundColor Green

Write-Host "=== Buoc 3/3: Tao database tren LocalDB rieng cua may nay ===" -ForegroundColor Cyan

function Invoke-SqlBatchFile {
    param([string]$ConnectionString, [string]$FilePath)
    # BAT BUOC -Encoding UTF8: cac file .sql khong co BOM, Get-Content mac dinh se doc
    # theo bang ma he thong (vi du Windows-1252) thay vi UTF-8, lam hong het tieng Viet
    # co dau ngay luc ghi vao database (da gap loi nay thuc te, khong phai gia dinh).
    $sql = Get-Content -Raw -Path $FilePath -Encoding UTF8
    $batches = [System.Text.RegularExpressions.Regex]::Split($sql, '(?im)^\s*GO\s*$')
    $conn = New-Object System.Data.SqlClient.SqlConnection($ConnectionString)
    $conn.Open()
    try {
        foreach ($batch in $batches) {
            if ($batch.Trim().Length -gt 0) {
                $cmd = $conn.CreateCommand()
                $cmd.CommandText = $batch
                $cmd.CommandTimeout = 180
                $cmd.ExecuteNonQuery() | Out-Null
            }
        }
    } finally {
        $conn.Close()
    }
}

$dbName = "KiemTraPA"
$localDbInstance = "(localdb)\MSSQLLocalDB"

$masterConn = "Server=$localDbInstance;Integrated Security=True;Database=master;Connect Timeout=30"
$conn = New-Object System.Data.SqlClient.SqlConnection($masterConn)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "IF DB_ID('$dbName') IS NULL CREATE DATABASE [$dbName];"
$cmd.ExecuteNonQuery() | Out-Null
$conn.Close()
Write-Host "Da dam bao database '$dbName' ton tai tren $localDbInstance." -ForegroundColor Green

$dbConn = "Server=$localDbInstance;Integrated Security=True;Database=$dbName;Connect Timeout=30"
# I/#10 (phan bien 23/12): KHONG chay lai 01_schema.sql (DROP TABLE) tren CSDL da co du lieu.
$daCoSchema = $false
$c0 = New-Object System.Data.SqlClient.SqlConnection($dbConn)
$c0.Open()
try {
    $k0 = $c0.CreateCommand()
    $k0.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL THEN 0 ELSE 1 END"
    $daCoSchema = ([int]$k0.ExecuteScalar()) -eq 1
} finally { $c0.Close() }
$chayScript = $true
if ($daCoSchema) {
    Write-Host "[CANH BAO] Database '$dbName' DA CO bang du lieu. Chay lai toan bo script se DROP + tao lai bang (01_schema.sql) va MAT HET DU LIEU." -ForegroundColor Yellow
    Write-Host "Nang cap CSDL dang dung: sao luu truoc, roi chi chay cac script CHUA chay theo database\_THU_TU_CHAY.md (vd 22, 23, 24)." -ForegroundColor Yellow
    $traLoi = Read-Host "Go dung 'XOA DU LIEU' de van chay lai toan bo (go khac = bo qua buoc chay script, giu du lieu)"
    if ($traLoi -ne "XOA DU LIEU") {
        $chayScript = $false
        Write-Host "Bo qua buoc chay script SQL (giu nguyen du lieu)." -ForegroundColor Green
    }
}
if ($chayScript) {
    $scriptFiles = Get-ChildItem (Join-Path $root "database") -Filter "*.sql" | Sort-Object Name
    foreach ($f in $scriptFiles) {
        Write-Host "  Chay $($f.Name) ..."
        Invoke-SqlBatchFile -ConnectionString $dbConn -FilePath $f.FullName
    }
    Write-Host "Da chay xong $($scriptFiles.Count) script SQL." -ForegroundColor Green
}

$webConfigPath = Join-Path $root "src\KiemTraPA.Web\Web.config"
[xml]$xml = Get-Content $webConfigPath
$csNode = $xml.configuration.connectionStrings.add | Where-Object { $_.name -eq "KiemTraPAConnection" }
$csNode.connectionString = "Server=$localDbInstance;Database=$dbName;Integrated Security=True"
$xml.Save($webConfigPath)
Write-Host "Da cap nhat Web.config tro ve database vua tao." -ForegroundColor Green

Write-Host ""
Write-Host "XONG! Chay 'run_iisexpress.bat' de mo phan mem, dang nhap 'admin' bang mat khau trong App_Data\admin_mat_khau_lan_dau.txt (hoac bien KIEMTRAPA_ADMIN_PASSWORD), roi doi mat khau." -ForegroundColor Green
