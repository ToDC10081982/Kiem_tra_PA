# ============================================================
#  setup_dev_env.ps1 - Chay 1 LAN duy nhat, voi quyen Administrator
#  (chuot phai PowerShell -> "Run as administrator", roi:
#   cd D:\AITest\Kiem_Tra_PA\KiemTraPA ; .\setup_dev_env.ps1)
#
#  Lam 3 viec:
#   1. Them workload "ASP.NET and web development" + .NET Framework 4.6
#      targeting pack vao VS2022 BuildTools da cai san tren may.
#   2. Tai nuget.exe (neu chua co) va restore NuGet packages cho solution.
#   3. Build thu solution bang MSBuild de bat loi bien dich som.
# ============================================================

$ErrorActionPreference = "Stop"

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

if (-not (Test-IsAdmin)) {
    Write-Host "[LOI] Phai chay file nay voi quyen Administrator." -ForegroundColor Red
    exit 1
}

$installPath = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools"
$vsInstaller  = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vs_installer.exe"

Write-Host "=== Buoc 1/3: Them workload ASP.NET/Web + .NET 4.6 targeting pack ===" -ForegroundColor Cyan
if (-not (Test-Path $installPath)) {
    Write-Host "[LOI] Khong thay VS2022 BuildTools tai $installPath. Kiem tra lai duong dan cai dat." -ForegroundColor Red
    exit 1
}
$webTargets = Get-ChildItem "$installPath\MSBuild\Microsoft\VisualStudio\" -Recurse -Filter "Microsoft.WebApplication.targets" -ErrorAction SilentlyContinue | Select-Object -First 1

if (-not $webTargets) {
    & $vsInstaller modify `
        --installPath $installPath `
        --add Microsoft.VisualStudio.Workload.WebBuildTools `
        --add Microsoft.Net.Component.4.6.TargetingPack `
        --add Microsoft.Net.ComponentGroup.4.6.DeveloperTools `
        --includeRecommended `
        --quiet --norestart
    # "vs_installer.exe modify --quiet" chi KHOI DONG qua trinh cai dat nen (service),
    # roi tra lai ngay cho dong lenh - KHONG doi cai xong (khong co flag --wait hop le).
    # Phai tu cho den khi file targets xuat hien, toi da 15 phut.
    Write-Host "Dang cai workload (chay nen)... cho toi da 15 phut, dung tat terminal." -ForegroundColor Yellow
    $timeoutAt = (Get-Date).AddMinutes(15)
    while (-not $webTargets -and (Get-Date) -lt $timeoutAt) {
        Start-Sleep -Seconds 15
        $webTargets = Get-ChildItem "$installPath\MSBuild\Microsoft\VisualStudio\" -Recurse -Filter "Microsoft.WebApplication.targets" -ErrorAction SilentlyContinue | Select-Object -First 1
        Write-Host "  ... van dang cai, cho tiep (Ctrl+C de huy neu qua lau)" -ForegroundColor DarkGray
    }
}

if (-not $webTargets) {
    Write-Host "[LOI] Sau 15 phut van chua thay Microsoft.WebApplication.targets." -ForegroundColor Red
    Write-Host "Mo 'Visual Studio Installer' (tim trong Start Menu) bang tay, chon 'Build Tools 2022' -> Modify," -ForegroundColor Red
    Write-Host "tick 'ASP.NET and web development', bam Modify, cho cai xong roi chay lai script nay." -ForegroundColor Red
    exit 1
}
Write-Host "Da cai xong workload ASP.NET/Web." -ForegroundColor Green

Write-Host "=== Buoc 2/3: Tai nuget.exe va restore package ===" -ForegroundColor Cyan
$nugetDir = "C:\nuget"
$nugetExe = Join-Path $nugetDir "nuget.exe"
if (-not (Test-Path $nugetExe)) {
    New-Item -ItemType Directory -Force -Path $nugetDir | Out-Null
    Invoke-WebRequest -Uri "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe" -OutFile $nugetExe
}
& $nugetExe restore "$PSScriptRoot\KiemTraPA.sln"

Write-Host "=== Buoc 3/3: Build thu solution ===" -ForegroundColor Cyan
$msbuild = "$installPath\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild "$PSScriptRoot\KiemTraPA.sln" /p:Configuration=Debug /m /v:minimal

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "BUILD THANH CONG." -ForegroundColor Green
    Write-Host "Bao lai cho Claude de tiep tuc cau hinh database + chay thu."
} else {
    Write-Host ""
    Write-Host "BUILD LOI (xem log phia tren). Copy loi gui lai cho Claude de sua." -ForegroundColor Yellow
}
