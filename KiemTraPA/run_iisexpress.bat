@echo off
REM ============================================================
REM  run_iisexpress.bat - Chay phan mem KiemTraPA qua IIS Express
REM  (KHONG can quyen Administrator - chay duoi tai khoan Windows
REM  hien tai, nen ket noi LocalDB binh thuong, khong bi loi danh
REM  tinh nhu khi dung IIS Site/AppPool day du).
REM
REM  Sau khi chay, mo trinh duyet: http://localhost:8400/
REM  Dang nhap: admin, mat khau trong App_Data\admin_mat_khau_lan_dau.txt (hoac KIEMTRAPA_ADMIN_PASSWORD); bat buoc doi o lan dau.
REM  De dung: dong cua so nay (Ctrl+C roi Y, hoac dong cua so).
REM ============================================================
set IISEXPRESS="C:\Program Files\IIS Express\iisexpress.exe"
set WEBROOT=%~dp0src\KiemTraPA.Web
set PORT=8400

if not exist %IISEXPRESS% (
    echo [LOI] Khong tim thay IIS Express tai %IISEXPRESS%
    echo Cai bang: choco install iisexpress -y
    pause
    exit /b 1
)

echo Dang chay KiemTraPA tai http://localhost:%PORT%/ ...
echo Dang nhap: admin - mat khau lan dau trong App_Data\admin_mat_khau_lan_dau.txt
echo.
%IISEXPRESS% /path:"%WEBROOT%" /port:%PORT%
