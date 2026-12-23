# ============================================================
#  setup_iis_and_db.ps1 - Chay voi quyen Administrator, SAU KHI
#  setup_dev_env.ps1 da build thanh cong (co file
#  src\KiemTraPA.Web\bin\KiemTraPA.Web.dll).
#
#  Lam 4 viec:
#   1. Bat tinh nang IIS-ASPNET45 (dang ky ASP.NET 4.x voi IIS) neu chua co.
#   2. Tao Application Pool + Site ten "KiemTraPA" tro thang vao thu muc
#      src\KiemTraPA.Web (khong can publish rieng, dung de test nhanh).
#   3. Tao database "KiemTraPA" tren LocalDB (MSSQLLocalDB) va chay du
#      13 script trong database\ theo dung thu tu so.
#   4. Sua Web.config tro connection string "KiemTraPAConnection" ve LocalDB.
#
#  Sau khi chay xong, mo http://localhost:8085/ de kiem tra (hoac dung
#  start_checker.bat / stop_checker.bat / restart_checker.bat de dieu
#  khien Site/AppPool nay sau).
# ============================================================

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$webRoot = Join-Path $root "src\KiemTraPA.Web"
$port = 8085
$siteName = "KiemTraPA"
$appPoolName = "KiemTraPA"
$dbName = "KiemTraPA"
$localDbInstance = "(localdb)\MSSQLLocalDB"

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
if (-not (Test-IsAdmin)) {
    Write-Host "[LOI] Phai chay file nay voi quyen Administrator." -ForegroundColor Red
    exit 1
}

if (-not (Test-Path (Join-Path $webRoot "bin\KiemTraPA.Web.dll"))) {
    Write-Host "[LOI] Chua thay bin\KiemTraPA.Web.dll - hay chay setup_dev_env.ps1 va build thanh cong truoc." -ForegroundColor Red
    exit 1
}

# ---------- Buoc 1: Bat IIS-ASPNET45 ----------
Write-Host "=== Buoc 1/4: Bat tinh nang ASP.NET 4.x cho IIS ===" -ForegroundColor Cyan
$feature = Get-WindowsOptionalFeature -Online -FeatureName IIS-ASPNET45
if ($feature.State -ne "Enabled") {
    Enable-WindowsOptionalFeature -Online -FeatureName IIS-ASPNET45 -All -NoRestart | Out-Null
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -i
    & iisreset
    Write-Host "Da bat IIS-ASPNET45 va dang ky ASP.NET 4.x voi IIS." -ForegroundColor Green
} else {
    Write-Host "IIS-ASPNET45 da duoc bat tu truoc." -ForegroundColor Green
}

# ---------- Buoc 2: Tao AppPool + Site ----------
Write-Host "=== Buoc 2/4: Tao Application Pool + Site IIS ===" -ForegroundColor Cyan
$appcmd = "$env:windir\system32\inetsrv\appcmd.exe"

$poolExists = (& $appcmd list apppool "/name:$appPoolName") 2>$null
if (-not $poolExists) {
    & $appcmd add apppool "/name:$appPoolName" /managedRuntimeVersion:v4.0 /managedPipelineMode:Integrated
    Write-Host "Da tao Application Pool '$appPoolName'." -ForegroundColor Green
} else {
    Write-Host "Application Pool '$appPoolName' da ton tai." -ForegroundColor Green
}

$siteExists = (& $appcmd list site "/name:$siteName") 2>$null
if (-not $siteExists) {
    & $appcmd add site "/name:$siteName" "/physicalPath:$webRoot" "/bindings:http/*:${port}:"
    & $appcmd set app "$siteName/" "/applicationPool:$appPoolName"
    Write-Host "Da tao Site '$siteName' tai cong $port, tro vao $webRoot." -ForegroundColor Green
} else {
    Write-Host "Site '$siteName' da ton tai." -ForegroundColor Green
}

# ---------- Buoc 3: Tao database + chay script ----------
Write-Host "=== Buoc 3/4: Tao database LocalDB va chay script ===" -ForegroundColor Cyan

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

$masterConn = "Server=$localDbInstance;Integrated Security=True;Database=master"
$conn = New-Object System.Data.SqlClient.SqlConnection($masterConn)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "IF DB_ID('$dbName') IS NULL CREATE DATABASE [$dbName];"
$cmd.ExecuteNonQuery() | Out-Null
$conn.Close()
Write-Host "Da dam bao database '$dbName' ton tai tren $localDbInstance." -ForegroundColor Green

$dbConn = "Server=$localDbInstance;Integrated Security=True;Database=$dbName"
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

# ---------- Buoc 4: Sua Web.config ----------
Write-Host "=== Buoc 4/4: Cap nhat connection string trong Web.config ===" -ForegroundColor Cyan
$webConfigPath = Join-Path $webRoot "Web.config"
[xml]$xml = Get-Content $webConfigPath
$csNode = $xml.configuration.connectionStrings.add | Where-Object { $_.name -eq "KiemTraPAConnection" }
if ($csNode) {
    $csNode.connectionString = "Server=$localDbInstance;Database=$dbName;Integrated Security=True"
    $xml.Save($webConfigPath)
    Write-Host "Da cap nhat KiemTraPAConnection -> LocalDB." -ForegroundColor Green
} else {
    Write-Host "[CANH BAO] Khong tim thay connection string 'KiemTraPAConnection' trong Web.config - sua tay." -ForegroundColor Yellow
}

& iisreset /noforce

Write-Host ""
Write-Host "XONG. Mo trinh duyet: http://localhost:$port/" -ForegroundColor Green
Write-Host "Dang nhap: admin, mat khau lan dau trong App_Data\admin_mat_khau_lan_dau.txt (hoac bien KIEMTRAPA_ADMIN_PASSWORD); bat buoc doi o lan dang nhap dau." -ForegroundColor Yellow
