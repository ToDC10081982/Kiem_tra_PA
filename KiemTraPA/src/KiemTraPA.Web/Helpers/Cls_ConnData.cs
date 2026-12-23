using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Wrapper ADO.NET SQL Server dung chung cho toan he thong KiemTraPA.
    /// Moi thao tac DB BAT BUOC goi qua stored procedure (CommandType.StoredProcedure),
    /// KHONG duoc noi chuoi SQL. Connection string lay tu Web.config, key
    /// "KiemTraPAConnection".
    /// </summary>
    public static class Cls_ConnData
    {
        private const string ConnectionStringName = "KiemTraPAConnection";

        private static string ConnectionString
        {
            get
            {
                var css = ConfigurationManager.ConnectionStrings[ConnectionStringName];
                if (css == null)
                    throw new ConfigurationErrorsException("Khong tim thay connection string '" + ConnectionStringName + "' trong Web.config.");
                return css.ConnectionString;
            }
        }

        /// <summary>
        /// Chay stored procedure tra ve DataTable (du lieu 1 ket qua truy van).
        /// </summary>
        public static DataTable ExecuteDataTable(string spName, params SqlParameter[] ps)
        {
            var dt = new DataTable();
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(spName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);

                    using (var da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("Cls_ConnData.ExecuteDataTable [" + spName + "] loi: " + ex.ToString());
                throw;
            }
            return dt;
        }

        /// <summary>
        /// Chay stored procedure tra ve DataSet (nhieu bang ket qua, dung cho man hinh
        /// can load nhieu danh muc cung luc).
        /// </summary>
        public static DataSet ExecuteDataSet(string spName, params SqlParameter[] ps)
        {
            var dsResult = new DataSet();
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(spName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);

                    using (var da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dsResult);
                    }
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("Cls_ConnData.ExecuteDataSet [" + spName + "] loi: " + ex.ToString());
                throw;
            }
            return dsResult;
        }

        /// <summary>
        /// Chay stored procedure khong tra ve du lieu (Insert/Update/Delete).
        /// Tra ve so dong bi anh huong.
        /// </summary>
        public static int ExecuteNonQuery(string spName, params SqlParameter[] ps)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(spName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);

                    conn.Open();
                    return cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("Cls_ConnData.ExecuteNonQuery [" + spName + "] loi: " + ex.ToString());
                throw;
            }
        }

        /// <summary>
        /// Chay stored procedure tra ve 1 gia tri don (Scalar), vi du COUNT, SCOPE_IDENTITY.
        /// </summary>
        public static object ExecuteScalar(string spName, params SqlParameter[] ps)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(spName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);

                    conn.Open();
                    return cmd.ExecuteScalar();
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("Cls_ConnData.ExecuteScalar [" + spName + "] loi: " + ex.ToString());
                throw;
            }
        }

        /// <summary>
        /// Chay stored procedure co tham so OUTPUT (vi du @NewId OUTPUT khi Insert/Upsert).
        /// cmdAction cho phep caller doc gia tri cac tham so OUTPUT sau khi chay xong.
        /// </summary>
        public static void ExecuteNonQueryWithOutput(string spName, SqlParameter[] ps, Action<SqlParameter[]> afterExecute)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(spName, conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    afterExecute?.Invoke(ps);
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("Cls_ConnData.ExecuteNonQueryWithOutput [" + spName + "] loi: " + ex.ToString());
                throw;
            }
        }

        /// <summary>Ten bien moi truong (tuy chon) chua mat khau admin lan dau, &gt;= 8 ky tu.</summary>
        public const string BienMoiTruongMatKhauAdmin = "KIEMTRAPA_ADMIN_PASSWORD";

        /// <summary>Tep (duoi App_Data, khong phuc vu qua IIS) chua mat khau admin ngau nhien lan dau.</summary>
        public const string TepMatKhauAdminLanDau = "~/App_Data/admin_mat_khau_lan_dau.txt";

        /// <summary>
        /// Khoi tao tai khoan Admin neu bang TaiKhoan dang rong (goi 1 lan trong Application_Start).
        /// Dung dung ham Hash/GenerateSalt trong ClaimsHelper de dong bo thuat toan hash.
        ///
        /// C2 (ra soat 2026-12-23): KHONG con mat khau mac dinh co dinh trong ma nguon/log.
        /// - Neu co bien moi truong KIEMTRAPA_ADMIN_PASSWORD (&gt;= 8 ky tu) -> dung gia tri do.
        /// - Neu khong -> sinh mat khau ngau nhien 20 ky tu (RNG mat ma), ghi DUY NHAT vao tep
        ///   App_Data\admin_mat_khau_lan_dau.txt (App_Data khong duoc IIS phuc vu). Tep nay bi
        ///   xoa ngay khi admin doi mat khau (AccountController.DoiMatKhau).
        /// - Ca 2 truong hop: dat PhaiDoiMatKhau = 1 -> lan dang nhap dau bi ep doi mat khau.
        /// - Log CHI ghi "da tao admin, xem tep ...", KHONG ghi mat khau.
        /// </summary>
        public static void BootstrapAdminIfEmpty()
        {
            try
            {
                object count = ExecuteScalarRaw("SELECT COUNT(1) FROM dbo.TaiKhoan");
                long soLuong = count == null || count == DBNull.Value ? 0 : Convert.ToInt64(count);

                if (soLuong > 0) return;

                string matKhauMoiTruong = Environment.GetEnvironmentVariable(BienMoiTruongMatKhauAdmin);
                bool dungMoiTruong = !string.IsNullOrEmpty(matKhauMoiTruong) && matKhauMoiTruong.Length >= 8;
                if (!string.IsNullOrEmpty(matKhauMoiTruong) && !dungMoiTruong)
                    Cls_Log.LogWrite("BootstrapAdminIfEmpty: bien moi truong " + BienMoiTruongMatKhauAdmin + " ngan hon 8 ky tu, bo qua va sinh mat khau ngau nhien.");

                string matKhau = dungMoiTruong ? matKhauMoiTruong : SinhMatKhauNgauNhien(20);

                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash(matKhau, salt);

                var psNewId = new SqlParameter("@NewId", SqlDbType.BigInt) { Direction = ParameterDirection.Output };

                var ps = new[]
                {
                    new SqlParameter("@HoTen", "Quan tri he thong"),
                    new SqlParameter("@Email", "admin@kiemtrapa.local"),
                    new SqlParameter("@TenDangNhap", "admin"),
                    new SqlParameter("@MatKhauHash", hash),
                    new SqlParameter("@MatKhauSalt", salt),
                    new SqlParameter("@VaiTro", "Admin"),
                    new SqlParameter("@DonViId", DBNull.Value),
                    psNewId
                };

                ExecuteNonQueryWithOutput("sp_TaiKhoan_Insert", ps, null);

                long newId = psNewId.Value == null || psNewId.Value == DBNull.Value ? 0 : Convert.ToInt64(psNewId.Value);
                if (newId > 0) new DataAccess.Cls_sqlTaiKhoan().SetPhaiDoiMatKhau(newId, true);

                if (dungMoiTruong)
                {
                    Cls_Log.LogWrite("BootstrapAdminIfEmpty: Da tao tai khoan 'admin' voi mat khau lay tu bien moi truong " +
                        BienMoiTruongMatKhauAdmin + " (khong ghi mat khau vao log). Bat buoc doi mat khau o lan dang nhap dau.");
                }
                else
                {
                    string duongDan = System.Web.Hosting.HostingEnvironment.MapPath(TepMatKhauAdminLanDau);
                    if (!string.IsNullOrEmpty(duongDan))
                    {
                        System.IO.File.WriteAllText(duongDan,
                            "Tai khoan quan tri lan dau cua KiemTraPA" + Environment.NewLine +
                            "Ten dang nhap: admin" + Environment.NewLine +
                            "Mat khau tam: " + matKhau + Environment.NewLine +
                            "Tep nay tu xoa khi admin doi mat khau. Doc xong hay dang nhap va doi mat khau ngay." + Environment.NewLine,
                            new System.Text.UTF8Encoding(false));
                        try { System.IO.File.SetAttributes(duongDan, System.IO.FileAttributes.ReadOnly); } catch { }
                    }
                    Cls_Log.LogWrite("BootstrapAdminIfEmpty: Da tao tai khoan 'admin' voi mat khau NGAU NHIEN, ghi 1 lan vao App_Data\\admin_mat_khau_lan_dau.txt " +
                        "(khong ghi mat khau vao log). Bat buoc doi mat khau o lan dang nhap dau; tep se tu xoa sau khi doi.");
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("BootstrapAdminIfEmpty loi: " + ex.ToString());
            }
        }

        /// <summary>C2: xoa tep mat khau admin lan dau (goi sau khi admin doi mat khau thanh cong).</summary>
        public static void XoaTepMatKhauAdminLanDau()
        {
            try
            {
                string duongDan = System.Web.Hosting.HostingEnvironment.MapPath(TepMatKhauAdminLanDau);
                if (!string.IsNullOrEmpty(duongDan) && System.IO.File.Exists(duongDan))
                {
                    System.IO.File.SetAttributes(duongDan, System.IO.FileAttributes.Normal);
                    System.IO.File.Delete(duongDan);
                    Cls_Log.LogWrite("Da xoa tep App_Data\\admin_mat_khau_lan_dau.txt sau khi doi mat khau.");
                }
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("XoaTepMatKhauAdminLanDau loi: " + ex.Message);
            }
        }

        /// <summary>Sinh mat khau ngau nhien bang RNG mat ma (chu hoa, chu thuong, so, ky tu dac biet).</summary>
        private static string SinhMatKhauNgauNhien(int doDai)
        {
            const string bangKyTu = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%*-_=+";
            var ketQua = new char[doDai];
            var buf = new byte[4];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                for (int i = 0; i < doDai; i++)
                {
                    rng.GetBytes(buf);
                    uint v = BitConverter.ToUInt32(buf, 0);
                    ketQua[i] = bangKyTu[(int)(v % (uint)bangKyTu.Length)];
                }
            }
            return new string(ketQua);
        }

        /// <summary>
        /// Chi dung noi bo cho BootstrapAdminIfEmpty (kiem tra bang rong truoc khi co
        /// du lieu/stored procedure danh muc nao de goi). Day la truong hop duy nhat
        /// duoc phep chay SQL truc tiep (khong co tham so dong, khong co input nguoi
        /// dung) vi can chay truoc khi he thong co du lieu.
        /// </summary>
        private static object ExecuteScalarRaw(string sql)
        {
            using (var conn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandType = CommandType.Text;
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }
    }
}
