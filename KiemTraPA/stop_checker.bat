@echo off
REM ============================================================
REM  stop_checker.bat - Dung website KiemTraPA tren IIS
REM  Dung appcmd.exe (IIS) de stop Site + Application Pool.
REM  Can chay voi quyen Administrator.
REM  Neu ten Site/AppPool tren IIS cua ban khac "KiemTraPA",
REM  sua lai 2 bien SITE_NAME va APPPOOL_NAME duoi day.
REM ============================================================
setlocal

set SITE_NAME=KiemTraPA
set APPPOOL_NAME=KiemTraPA
set APPCMD="%windir%\system32\inetsrv\appcmd.exe"

net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [LOI] Phai chay file nay voi quyen Administrator.
    echo Chuot phai vao file -^> "Run as administrator".
    pause
    exit /b 1
)

if not exist %APPCMD% (
    echo [LOI] Khong tim thay appcmd.exe tai %APPCMD%
    echo IIS co the chua duoc cai tren may nay.
    pause
    exit /b 1
)

echo Dang dung Site "%SITE_NAME%"...
%APPCMD% stop site "%SITE_NAME%"

echo Dang dung Application Pool "%APPPOOL_NAME%"...
%APPCMD% stop apppool "%APPPOOL_NAME%"

echo.
echo Da dung xong phan mem KiemTraPA (Site + AppPool).
pause
endlocal
