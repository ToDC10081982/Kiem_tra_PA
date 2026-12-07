@echo off
REM ============================================================
REM  start_checker.bat - Khoi dong website KiemTraPA tren IIS
REM  Dung appcmd.exe (IIS) de start Application Pool + Site.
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

echo Dang khoi dong Application Pool "%APPPOOL_NAME%"...
%APPCMD% start apppool "%APPPOOL_NAME%"

echo Dang khoi dong Site "%SITE_NAME%"...
%APPCMD% start site "%SITE_NAME%"

echo.
echo Da khoi dong xong phan mem KiemTraPA (AppPool + Site).
pause
endlocal
