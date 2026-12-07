# ============================================================
#  install_prerequisites.ps1 - Chay 1 LAN DUY NHAT tren moi may,
#  voi quyen Administrator (chuot phai PowerShell -> Run as administrator).
#
#  Cai 3 cong cu can thiet de build + chay KiemTraPA tren may ca nhan:
#   1. Chocolatey (trinh quan ly cai dat, neu chua co)
#   2. Visual Studio Build Tools 2022 + workload ASP.NET/Web
#      (de bien dich project - khong phai IDE day du, nhe hon nhieu)
#   3. SQL Server Express LocalDB (database dung rieng cho 1 nguoi/may)
#   4. IIS Express (de chay thu website tren may minh)
#
#  Can mang Internet. Buoc 2 co the mat 10-20 phut tuy duong truyen
#  (tai khoang 2-4 GB). CHI CAN CHAY FILE NAY 1 LAN TREN MOI MAY.
# ============================================================
$ErrorActionPreference = "Stop"

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
if (-not (Test-IsAdmin)) {
    Write-Host "[LOI] Phai chay file nay voi quyen Administrator (chuot phai -> Run as administrator)." -ForegroundColor Red
    exit 1
}

$chocoExe = "$env:ChocolateyInstall\bin\choco.exe"
if (-not $env:ChocolateyInstall) { $chocoExe = "C:\ProgramData\chocolatey\bin\choco.exe" }

Write-Host "=== Buoc 1/4: Kiem tra / cai Chocolatey ===" -ForegroundColor Cyan
if (-not (Test-Path $chocoExe)) {
    Set-ExecutionPolicy Bypass -Scope Process -Force
    [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072
    Invoke-Expression ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))
    $chocoExe = "C:\ProgramData\chocolatey\bin\choco.exe"
}
if (-not (Test-Path $chocoExe)) {
    Write-Host "[LOI] Cai Chocolatey khong thanh cong. Xem huong dan tai https://chocolatey.org/install va cai bang tay, roi chay lai file nay." -ForegroundColor Red
    exit 1
}
Write-Host "Chocolatey: OK ($chocoExe)" -ForegroundColor Green

Write-Host "=== Buoc 2/4: Cai Visual Studio Build Tools 2022 + workload ASP.NET/Web ===" -ForegroundColor Cyan
Write-Host "(Co the mat 10-20 phut, dang tai ~2-4 GB. Dung tat terminal.)" -ForegroundColor Yellow
& $chocoExe install visualstudio2022buildtools -y --package-parameters "--add Microsoft.VisualStudio.Workload.WebBuildTools --add Microsoft.Net.Component.4.6.TargetingPack --includeRecommended --passive --norestart"

Write-Host "=== Buoc 3/4: Cai SQL Server Express LocalDB ===" -ForegroundColor Cyan
& $chocoExe install sqllocaldb -y

Write-Host "=== Buoc 4/4: Cai IIS Express ===" -ForegroundColor Cyan
& $chocoExe install iisexpress -y

Write-Host ""
Write-Host "XONG BUOC CAI CONG CU." -ForegroundColor Green
Write-Host "Tiep theo: dong cua so nay, mo PowerShell THUONG (khong can Admin) tai thu muc KiemTraPA," -ForegroundColor Yellow
Write-Host "chay: .\build_and_setup_db.ps1" -ForegroundColor Yellow
