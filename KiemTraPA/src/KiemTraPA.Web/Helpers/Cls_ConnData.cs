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

        /// <summary>
        /// Khoi tao tai khoan Admin mac dinh neu bang TaiKhoan dang rong (goi 1 lan
        /// trong Application_Start). Dung dung ham Hash/GenerateSalt trong ClaimsHelper
        /// de dam bao thuat toan hash dong bo voi luc dang nhap.
        /// Tai khoan mac dinh: admin / Admin@123 / VaiTro = Admin.
        /// </summary>
        public static void BootstrapAdminIfEmpty()
        {
            try
            {
                object count = ExecuteScalarRaw("SELECT COUNT(1) FROM dbo.TaiKhoan");
                long soLuong = count == null || count == DBNull.Value ? 0 : Convert.ToInt64(count);

                if (soLuong > 0) return;

                string salt = ClaimsHelper.GenerateSalt();
                string hash = ClaimsHelper.Hash("Admin@123", salt);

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

                Cls_Log.LogWrite("BootstrapAdminIfEmpty: Da tao tai khoan admin mac dinh (admin/Admin@123). HAY DOI MAT KHAU NGAY SAU KHI TRIEN KHAI.");
            }
            catch (Exception ex)
            {
                Cls_Log.LogWrite("BootstrapAdminIfEmpty loi: " + ex.ToString());
            }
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
