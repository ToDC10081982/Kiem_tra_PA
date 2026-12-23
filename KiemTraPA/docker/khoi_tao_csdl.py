"""Khoi tao CSDL KiemTraPA trong container SQL Server (docker compose up -d truoc).

    py -3 khoi_tao_csdl.py            tao DB + chay script 01..24 NEU CHUA co bang dbo.TaiKhoan, tao tai khoan ung dung
    py -3 khoi_tao_csdl.py --tai-khoan-ung-dung   chi tao/dat lai tai khoan ung dung + ghi ketnoi.local.config

An toan: KHONG bao gio chay 01_schema.sql (DROP TABLE) khi DB da co du lieu. Mat khau doc tu docker/.env,
truyen cho sqlcmd qua bien moi truong SQLCMDPASSWORD hoac stdin, KHONG dua vao dong lenh, KHONG in ra man hinh.
Ghi App_Data/ketnoi.local.config (khong commit) chua chuoi ket noi cua tai khoan ung dung (khong dung sa).
"""
import os
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
DB_DIR = HERE.parent / "database"
WEB = HERE.parent / "src" / "KiemTraPA.Web"
CONTAINER = os.environ.get("FA_KIEMTRAPA_CONTAINER", "kiemtrapa-sql")
SQLCMD = "/opt/mssql-tools18/bin/sqlcmd"
APP_LOGIN = "kiemtrapa_app"
ORDER = ["01_schema.sql", "02_seed_core.sql", "03_seed_tieuchi.sql", "04_seed_vanban.sql", "05_schema_congvan.sql",
         "06_schema_snapshot_giamsat.sql", "10_sp_core.sql", "11_sp_tieuchi.sql", "12_sp_vanban.sql",
         "13_sp_doicongtac.sql", "14_sp_phuongan.sql", "15_sp_danhgia.sql", "16_sp_dashboard.sql", "17_sp_baocao.sql",
         "18_sp_taikhoan_bosung.sql", "19_sp_phuongan_file_bosung.sql", "20_seed_tieuchi_cv187.sql",
         "21_sp_danhgia_fix_lastmodifiedat.sql", "22_schema_fa_lien_ket.sql", "23_fix_baocao_donvi.sql",
         "24_sp_fa_api.sql"]


def doc_env():
    d = {}
    for line in (HERE / ".env").read_text(encoding="ascii").splitlines():
        if "=" in line and not line.startswith("#"):
            k, v = line.split("=", 1)
            d[k.strip()] = v.strip()
    return d


ENV = doc_env()


def docker(*args, stdin=None, sa=True, timeout=600):
    env = {**os.environ}
    if sa:
        env["SQLCMDPASSWORD"] = ENV["MSSQL_SA_PASSWORD"]
    cmd = ["docker", *args]
    return subprocess.run(cmd, input=stdin, capture_output=True, text=True, encoding="utf-8", errors="replace",
                          env=env, timeout=timeout)


def sqlcmd(*args, stdin=None):
    return docker("exec", "-i", "-e", "SQLCMDPASSWORD", CONTAINER, SQLCMD, "-S", "localhost", "-U", "sa", "-C", "-b",
                  *args, stdin=stdin)


def loi(msg):
    print("LOI:", msg)
    sys.exit(1)


def co_bang_tai_khoan():
    r = sqlcmd("-d", "KiemTraPA", "-h", "-1", "-W", "-Q",
               "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'dbo.TaiKhoan',N'U') IS NULL THEN 0 ELSE 1 END")
    return r.returncode == 0 and r.stdout.strip().splitlines()[-1].strip() == "1"


def tao_db():
    r = sqlcmd("-Q", "IF DB_ID(N'KiemTraPA') IS NULL CREATE DATABASE [KiemTraPA]")
    if r.returncode != 0:
        loi("tao DB that bai: " + r.stdout[-300:] + r.stderr[-300:])


def chay_script():
    if co_bang_tai_khoan():
        print("DB da co bang dbo.TaiKhoan: KHONG chay lai script (tranh DROP TABLE). Dung --tai-khoan-ung-dung hoac chay tay script moi.")
        return
    r = docker("exec", CONTAINER, "mkdir", "-p", "/tmp/kiemtrapa_sql", sa=False)
    for ten in ORDER:
        f = DB_DIR / ten
        if not f.exists():
            loi("thieu " + ten)
        r = docker("cp", str(f), f"{CONTAINER}:/tmp/kiemtrapa_sql/{ten}", sa=False)
        if r.returncode != 0:
            loi("docker cp " + ten + ": " + r.stderr[-200:])
        r = sqlcmd("-d", "KiemTraPA", "-I", "-f", "65001", "-i", f"/tmp/kiemtrapa_sql/{ten}")
        if r.returncode != 0:
            loi(f"{ten} that bai:\n" + (r.stdout + r.stderr)[-1200:])
        print("OK", ten)
    docker("exec", CONTAINER, "rm", "-rf", "/tmp/kiemtrapa_sql", sa=False)


def tai_khoan_ung_dung():
    mk = ENV["KIEMTRAPA_APP_PASSWORD"]
    if "'" in mk:
        loi("mat khau ung dung khong duoc chua dau nhay don")
    sql = f"""
IF SUSER_ID(N'{APP_LOGIN}') IS NULL CREATE LOGIN [{APP_LOGIN}] WITH PASSWORD = N'{mk}', CHECK_POLICY = OFF, DEFAULT_DATABASE = [KiemTraPA];
ELSE ALTER LOGIN [{APP_LOGIN}] WITH PASSWORD = N'{mk}';
GO
USE [KiemTraPA];
IF USER_ID(N'{APP_LOGIN}') IS NULL CREATE USER [{APP_LOGIN}] FOR LOGIN [{APP_LOGIN}];
ALTER ROLE db_datareader ADD MEMBER [{APP_LOGIN}];
ALTER ROLE db_datawriter ADD MEMBER [{APP_LOGIN}];
GRANT EXECUTE ON SCHEMA::dbo TO [{APP_LOGIN}];
GO
"""
    r = sqlcmd("-i", "/dev/stdin", stdin=sql)
    if r.returncode != 0:
        loi("tao tai khoan ung dung that bai: " + (r.stdout + r.stderr)[-300:].replace(mk, "***"))
    cs = (f'<connectionStrings>\n  <add name="KiemTraPAConnection" connectionString="Server=127.0.0.1,1433;Database=KiemTraPA;'
          f'User ID={APP_LOGIN};Password={mk};Encrypt=True;TrustServerCertificate=True;Application Name=KiemTraPA" '
          f'providerName="System.Data.SqlClient" />\n</connectionStrings>\n')
    p = WEB / "App_Data" / "ketnoi.local.config"
    p.parent.mkdir(exist_ok=True)
    p.write_text(cs, encoding="utf-8")
    print("OK tai khoan ung dung + App_Data/ketnoi.local.config")


if __name__ == "__main__":
    if "--tai-khoan-ung-dung" not in sys.argv:
        tao_db()
        chay_script()
    tai_khoan_ung_dung()
