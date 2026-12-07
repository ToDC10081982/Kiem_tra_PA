@echo off
REM ============================================================
REM  rebuild_solution.bat - Build lai (Rebuild) toan bo solution
REM  KiemTraPA.sln bang dong lenh, khong can mo Visual Studio.
REM
REM  Tu dong do tim MSBuild.exe theo thu tu uu tien:
REM    1) VS 2022 (Community/Professional/Enterprise/BuildTools)
REM    2) VS 2019 (Community/Professional/Enterprise/BuildTools)
REM  Luu y: ban VS 2019 BuildTools (neu chi cai rieng, khong co
REM  workload "ASP.NET and web development") se THIEU
REM  Microsoft.WebApplication.targets va build se loi - khi do
REM  can cai them workload do, hoac dung ban 2022 (da xac nhan co
REM  san workload nay tren may nay, 2026-12-07).
REM
REM  Ket qua: DLL moi nam o src\KiemTraPA.Web\bin\KiemTraPA.Web.dll
REM ============================================================
setlocal enabledelayedexpansion

set SOLUTION=%~dp0KiemTraPA.sln
set CONFIG=Debug

set MSBUILD=
for %%P in (
    "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
) do (
    if exist %%P (
        set MSBUILD=%%~P
        goto :found
    )
)

:found
if "%MSBUILD%"=="" (
    echo [LOI] Khong tim thay MSBuild.exe cua Visual Studio 2019/2022 tren may nay.
    echo Hay mo solution bang Visual Studio va dung menu Build ^> Rebuild Solution.
    pause
    exit /b 1
)

echo Dung MSBuild: %MSBUILD%
echo Dang Rebuild %SOLUTION% (cau hinh %CONFIG%) ...
echo.

"%MSBUILD%" "%SOLUTION%" /p:Configuration=%CONFIG% /t:Rebuild /v:minimal /nologo

if errorlevel 1 (
    echo.
    echo [LOI] Build that bai - xem loi chi tiet o tren.
    pause
    exit /b 1
)

echo.
echo Build thanh cong. DLL moi: src\KiemTraPA.Web\bin\KiemTraPA.Web.dll
pause
