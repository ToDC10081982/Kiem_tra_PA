using System;
using System.Data.SqlClient;
using System.IO;
using System.Text;

namespace KiemTraPA.Web.Helpers
{
    /// <summary>
    /// Ghi log loi/thao tac he thong. Ghi ra file theo ngay va ghi audit trail
    /// vao bang NhatKyThaoTac qua stored procedure sp_NhatKyThaoTac_Insert.
    /// </summary>
    public static class Cls_Log
    {
        private static readonly object _lock = new object();

        /// <summary>
        /// Ghi 1 dong log vao file App_Data\Logs\log_{yyyyMMdd}.txt.
        /// Khong bao gio throw ra ngoai (log loi ma lam sap ung dung la vo ly).
        /// </summary>
        public static void LogWrite(string content)
        {
            try
            {
                string folder = System.Web.Hosting.HostingEnvironment.IsHosted
                    ? System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/Logs")
                    : AppDomain.CurrentDomain.BaseDirectory + "App_Data\\Logs";

                if (string.IsNullOrEmpty(folder)) return;

                lock (_lock)
                {
                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string filePath = Path.Combine(folder, "log_" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
                    string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content + Environment.NewLine +
                                  "----------------------------------------" + Environment.NewLine;

                    File.AppendAllText(filePath, line, Encoding.UTF8);
                }
            }
            catch
            {
                // Khong de loi ghi log lam gay ung dung chinh.
            }
        }

        /// <summary>
        /// Ghi nhat ky thao tac nghiep vu (ai lam gi, luc nao) vao bang NhatKyThaoTac.
        /// </summary>
        /// <param name="taiKhoanId">Id nguoi thao tac (null neu chua dang nhap, vi du: dang nhap that bai).</param>
        /// <param name="hanhDong">Ten hanh dong, vi du: "DangNhap", "TaoPhuongAn", "DuyetDanhGia".</param>
        /// <param name="doiTuong">Ten doi tuong bi tac dong, vi du: "PhuongAn", "TaiKhoan".</param>
        /// <param name="doiTuongId">Id cua doi tuong bi tac dong (co the null).</param>
        /// <param name="chiTiet">Chi tiet them (JSON hoac text mo ta).</param>
        public static void WriteAudit(long? taiKhoanId, string hanhDong, string doiTuong, long? doiTuongId, string chiTiet)
        {
            try
            {
                var ps = new[]
                {
                    new SqlParameter("@TaiKhoanId", taiKhoanId.HasValue ? (object)taiKhoanId.Value : DBNull.Value),
                    new SqlParameter("@HanhDong", hanhDong ?? string.Empty),
                    new SqlParameter("@DoiTuong", (object)doiTuong ?? DBNull.Value),
                    new SqlParameter("@DoiTuongId", doiTuongId.HasValue ? (object)doiTuongId.Value : DBNull.Value),
                    new SqlParameter("@ChiTiet", (object)chiTiet ?? DBNull.Value)
                };

                Cls_ConnData.ExecuteNonQuery("sp_NhatKyThaoTac_Insert", ps);
            }
            catch (Exception ex)
            {
                // Audit la thu yeu, khong de loi ghi audit anh huong luong chinh.
                LogWrite("WriteAudit loi: " + ex.ToString());
            }
        }
    }
}
