@echo off
REM ============================================================
REM  run_fa.bat - Chay KiemTraPA cho he thong Fault_Analysis
REM  (Gateway tro ly / Portal goi API http://localhost:8400/api/fa/...).
REM  - Cong 8400, chi localhost (IIS Express /path mac dinh chi nghe localhost).
REM  - Khong dung cong 8090 (cong do thuoc Portal Fault_Analysis).
REM  - Khong pause, khong in thong tin dang nhap: Portal/fa.py co the goi file nay.
REM  - Truoc khi chay: da build (rebuild_solution.bat) va da chay database\22_, 24_.
REM ============================================================
setlocal
set "IISEXPRESS=%ProgramFiles%\IIS Express\iisexpress.exe"
set "WEBROOT=%~dp0src\KiemTraPA.Web"
set "PORT=8400"

if not exist "%IISEXPRESS%" (
    echo [LOI] Khong tim thay IIS Express tai "%IISEXPRESS%"
    exit /b 1
)
if not exist "%WEBROOT%\bin\KiemTraPA.Web.dll" (
    echo [LOI] Chua build: thieu "%WEBROOT%\bin\KiemTraPA.Web.dll" - chay rebuild_solution.bat truoc.
    exit /b 1
)

echo KiemTraPA (Fault_Analysis) tai http://localhost:%PORT%/  - API: http://localhost:%PORT%/api/fa/health
"%IISEXPRESS%" /path:"%WEBROOT%" /port:%PORT%
exit /b %ERRORLEVEL%
