# ============================================================
#  setup_sql_auth.ps1 - Chay voi quyen Administrator.
#  Thay vi dua vao Windows Integrated Security (IIS AppPool identity
#  khong trung voi user so huu LocalDB -> "share" instance bi loi named
#  pipe tren may nay), chuyen sang SQL Authentication: tao 1 SQL login
#  rieng cho ung dung, khong phu thuoc danh tinh Windows nao ca.
#
#  Lam:
#   1. Bat Mixed Mode authentication tren instance MSSQLLocalDB (can
#      restart instance de ap dung).
#   2. Tao SQL login "kiemtrapa_app" + user tren database KiemTraPA,
#      cap quyen db_owner.
#   3. Sua Web.config dung User ID/Password thay Integrated Security.
# ============================================================
$ErrorActionPreference = "Stop"

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
if (-not (Test-IsAdmin)) {
    Write-Host "[LOI] Phai chay voi quyen Administrator." -ForegroundColor Red
    exit 1
}

$webConfigPath = "D:\AITest\Kiem_Tra_PA\KiemTraPA\src\KiemTraPA.Web\Web.config"
$sqlLogin = "kiemtrapa_app"
$sqlPassword = "KTPA_" + [Guid]::NewGuid().ToString("N").Substring(0,20) + "!Aa1"

Write-Host "=== Buoc 0: Stop + restart instance DUOI quyen Admin ===" -ForegroundColor Cyan
Write-Host "(LocalDB truoc do co the da duoc 1 tien trinh KHONG elevated khoi dong -" -ForegroundColor DarkGray
Write-Host " tien trinh engine ke thua quyen cua nguoi goi dau tien, nen xp_instance_regwrite" -ForegroundColor DarkGray
Write-Host " can engine duoc khoi dong boi chinh script Admin nay.)" -ForegroundColor DarkGray
sqllocaldb stop MSSQLLocalDB -i 2>&1 | Out-Null
Start-Sleep -Seconds 2
sqllocaldb stop MSSQLLocalDB -k 2>&1 | Out-Null
Start-Sleep -Seconds 2

Write-Host "=== Buoc 1: Bat Mixed Mode authentication ===" -ForegroundColor Cyan
$connStr = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=master;Connect Timeout=15"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()
Write-Host "Da ket noi (engine duoc khoi dong lai boi phien Admin nay)." -ForegroundColor Green
$cmd = $conn.CreateCommand()
$cmd.CommandText = "EXEC xp_instance_regwrite N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'LoginMode', REG_DWORD, 2;"
$cmd.ExecuteNonQuery() | Out-Null
$conn.Close()
Write-Host "Da bat Mixed Mode (ghi registry). Restart instance de ap dung..." -ForegroundColor Green

sqllocaldb stop MSSQLLocalDB -i
Start-Sleep -Seconds 2
sqllocaldb start MSSQLLocalDB
Start-Sleep -Seconds 2

Write-Host "=== Buoc 2: Tao SQL login + user ===" -ForegroundColor Cyan
$connStr2 = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=master;Connect Timeout=15"
$conn2 = New-Object System.Data.SqlClient.SqlConnection($connStr2)
$conn2.Open()
$cmd2 = $conn2.CreateCommand()
$cmd2.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM sys.sql_logins WHERE name = N'$sqlLogin')
    CREATE LOGIN [$sqlLogin] WITH PASSWORD = N'$sqlPassword', CHECK_POLICY = OFF;
ELSE
    ALTER LOGIN [$sqlLogin] WITH PASSWORD = N'$sqlPassword';
"@
$cmd2.ExecuteNonQuery() | Out-Null
$conn2.Close()

$connStr3 = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=KiemTraPA;Connect Timeout=15"
$conn3 = New-Object System.Data.SqlClient.SqlConnection($connStr3)
$conn3.Open()
$cmd3 = $conn3.CreateCommand()
$cmd3.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$sqlLogin')
    CREATE USER [$sqlLogin] FOR LOGIN [$sqlLogin];
IF NOT EXISTS (SELECT 1 FROM sys.database_role_members rm
    JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
    JOIN sys.database_principals m ON rm.member_principal_id = m.principal_id
    WHERE r.name = 'db_owner' AND m.name = N'$sqlLogin')
    ALTER ROLE db_owner ADD MEMBER [$sqlLogin];
"@
$cmd3.ExecuteNonQuery() | Out-Null
$conn3.Close()
Write-Host "Da tao SQL login '$sqlLogin' va cap db_owner tren KiemTraPA." -ForegroundColor Green

Write-Host "=== Buoc 3: Sua Web.config ===" -ForegroundColor Cyan
[xml]$xml = Get-Content $webConfigPath
$csNode = $xml.configuration.connectionStrings.add | Where-Object { $_.name -eq "KiemTraPAConnection" }
$csNode.connectionString = "Server=(localdb)\MSSQLLocalDB;Database=KiemTraPA;User ID=$sqlLogin;Password=$sqlPassword"
$xml.Save($webConfigPath)
Write-Host "Da sua connection string dung SQL Authentication." -ForegroundColor Green

Write-Host ""
Write-Host "XONG. SQL login: $sqlLogin / $sqlPassword (da luu vao Web.config, chi dung cho may dev nay)." -ForegroundColor Green
