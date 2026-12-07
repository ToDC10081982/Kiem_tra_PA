# ============================================================
#  setup_localdb_share.ps1 - Chay voi quyen Administrator.
#  IIS AppPool chay duoi identity rieng ("IIS APPPOOL\KiemTraPA"), KHONG
#  phai user Windows dang dang nhap, nen khong tu ket noi duoc vao LocalDB
#  instance ca nhan (MSSQLLocalDB) cua user nay. Script nay:
#   1. Chia se (share) instance MSSQLLocalDB ra ten dung chung "KiemTraPAShared".
#   2. Tao SQL login + user cho "IIS APPPOOL\KiemTraPA", cap quyen db_owner
#      tren database KiemTraPA (du cho test - sieu han che hon khi len production).
#   3. Sua Web.config tro ve "(localdb)\.\KiemTraPAShared".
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

$sharedName = "KiemTraPAShared"
$appPoolIdentity = "IIS APPPOOL\KiemTraPA"
$webConfigPath = "D:\AITest\Kiem_Tra_PA\KiemTraPA\src\KiemTraPA.Web\Web.config"

Write-Host "=== Buoc 0: Dam bao instance dang chay (duong dan rieng cua owner) ===" -ForegroundColor Cyan
$connTest = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=master;Connect Timeout=15"
$t = New-Object System.Data.SqlClient.SqlConnection($connTest)
$t.Open(); $t.Close()
Write-Host "Instance dang chay, ket noi duoc qua duong dan rieng." -ForegroundColor Green

Write-Host "=== Buoc 1: Chia se LocalDB instance ===" -ForegroundColor Cyan
sqllocaldb share MSSQLLocalDB $sharedName
sqllocaldb info MSSQLLocalDB

Write-Host "=== Buoc 2: Tao SQL login/user cho AppPool identity (qua duong dan RIENG cua owner - KHONG qua ten shared, vi owner ket noi qua ten shared hay bi loi pipe tren may nay; CREATE LOGIN la DDL cap instance, khong can qua shared) ===" -ForegroundColor Cyan
$connStr = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=master;Connect Timeout=15"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'$appPoolIdentity')
    CREATE LOGIN [$appPoolIdentity] FROM WINDOWS;
"@
$cmd.ExecuteNonQuery() | Out-Null
$conn.Close()

$connStrDb = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Database=KiemTraPA;Connect Timeout=15"
$conn2 = New-Object System.Data.SqlClient.SqlConnection($connStrDb)
$conn2.Open()
$cmd2 = $conn2.CreateCommand()
$cmd2.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$appPoolIdentity')
    CREATE USER [$appPoolIdentity] FOR LOGIN [$appPoolIdentity];
IF NOT EXISTS (SELECT 1 FROM sys.database_role_members rm
    JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
    JOIN sys.database_principals m ON rm.member_principal_id = m.principal_id
    WHERE r.name = 'db_owner' AND m.name = N'$appPoolIdentity')
    ALTER ROLE db_owner ADD MEMBER [$appPoolIdentity];
"@
$cmd2.ExecuteNonQuery() | Out-Null
$conn2.Close()
Write-Host "Da tao login/user va cap db_owner cho $appPoolIdentity tren database KiemTraPA." -ForegroundColor Green

Write-Host "=== Buoc 3: Sua Web.config ===" -ForegroundColor Cyan
[xml]$xml = Get-Content $webConfigPath
$csNode = $xml.configuration.connectionStrings.add | Where-Object { $_.name -eq "KiemTraPAConnection" }
$csNode.connectionString = "Server=(localdb)\.\$sharedName;Database=KiemTraPA;Integrated Security=True"
$xml.Save($webConfigPath)
Write-Host "Da sua connection string -> (localdb)\.\$sharedName" -ForegroundColor Green

Write-Host ""
Write-Host "XONG." -ForegroundColor Green
