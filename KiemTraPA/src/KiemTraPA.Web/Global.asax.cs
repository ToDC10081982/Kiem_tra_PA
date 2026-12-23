using System;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Entry point ung dung. Dang ky Route/Bundle/Filter va seed tai khoan Admin
    /// mac dinh (neu bang TaiKhoan rong) luc khoi dong.
    /// </summary>
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            try
            {
                // Tao tai khoan admin (mat khau tu bien moi truong hoac ngau nhien, xem Cls_ConnData)
                // neu bang TaiKhoan dang rong (lan chay dau tien).
                Cls_ConnData.BootstrapAdminIfEmpty();
            }
            catch (Exception ex)
            {
                // Khong de loi ket noi CSDL luc khoi dong lam sap hoan toan ung dung;
                // ghi log de quan tri vien kiem tra connection string / da chay 01_schema.sql hay chua.
                Cls_Log.LogWrite("Application_Start: BootstrapAdminIfEmpty loi (kiem tra connection string / da chay database\\01_schema.sql, 10_sp_core.sql hay chua): " + ex.ToString());
            }
        }

        /// <summary>
        /// BAT BUOC de [Authorize(Roles = "...")] hoat dong dung: he thong dung
        /// FormsAuthentication tu dung, vai tro (VaiTro) luu trong UserData cua ticket
        /// (xem ClaimsHelper), KHONG phai trong role provider chuan cua ASP.NET. Neu
        /// khong gan lai Context.User thanh mot principal co mang role nay,
        /// User.IsInRole(...) va [Authorize(Roles=...)] LUON tra ve false du dang nhap
        /// dung - da gap loi nay thuc te (DoiCongTac/Save bi tu choi voi tai khoan Admin).
        ///
        /// T4 (ra soat 2026-12-23): truoc day vai tro/don vi lay HOAN TOAN tu ticket (song toi 8
        /// gio) - khoa tai khoan hay ha vai tro khong co hieu luc cho toi khi ticket het han. Nay
        /// moi request doc lai HieuLuc/VaiTro/DonViId tu CSDL (sp_TaiKhoan_GetByTenDangNhap), co
        /// cache trong bo nho TOI DA 2 phut (ThoiGianCacheTrangThai). Tai khoan bi khoa / bi xoa /
        /// Id khong khop ticket -> dang xuat ngay (request tiep tuc nhu nguoi chua dang nhap).
        /// Loi CSDL tam thoi -> ghi log va dung tam thong tin trong ticket (khong lam sap ca app).
        /// </summary>
        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            var ctx = HttpContext.Current;
            var identity = ctx?.User?.Identity as FormsIdentity;
            if (identity == null || !identity.IsAuthenticated) return;

            long? ticketUserId = ClaimsHelper.UserId;
            TrangThaiTaiKhoan tt = null;
            bool loiCsdl = false;
            try
            {
                tt = LayTrangThaiTaiKhoan(identity.Name);
            }
            catch (Exception ex)
            {
                loiCsdl = true;
                Cls_Log.LogWrite("Application_PostAuthenticateRequest: khong kiem tra lai duoc trang thai tai khoan tu CSDL, tam dung thong tin ticket: " + ex.Message);
            }

            if (!loiCsdl && (tt == null || !tt.HieuLuc || !ticketUserId.HasValue || tt.Id != ticketUserId.Value))
            {
                FormsAuthentication.SignOut();
                var anDanh = new GenericPrincipal(new GenericIdentity(string.Empty), new string[0]);
                ctx.User = anDanh;
                System.Threading.Thread.CurrentPrincipal = anDanh;
                return;
            }

            if (tt != null)
                ClaimsHelper.GhiDeTuCsdl(tt.Id, tt.DonViId, tt.VaiTro, tt.HoTen, tt.PhaiDoiMatKhau);

            string vaiTro = ClaimsHelper.VaiTro;
            var roles = string.IsNullOrEmpty(vaiTro) ? new string[0] : new[] { vaiTro };
            var principal = new GenericPrincipal(identity, roles);
            ctx.User = principal;
            System.Threading.Thread.CurrentPrincipal = principal;
        }

        // ================================================================ T4: cache trang thai tai khoan

        private static readonly TimeSpan ThoiGianCacheTrangThai = TimeSpan.FromMinutes(2);
        private static int _phienBanCache;

        private sealed class TrangThaiTaiKhoan
        {
            public long Id;
            public bool HieuLuc;
            public string VaiTro;
            public long? DonViId;
            public string HoTen;
            public bool PhaiDoiMatKhau;
        }

        /// <summary>Gia tri dat vao cache khi tai khoan KHONG ton tai (HttpRuntime.Cache khong nhan null).</summary>
        private static readonly object KhongTonTai = new object();

        private static string KhoaCache(string tenDangNhap)
        {
            return "KiemTraPA_TrangThaiTK_" + System.Threading.Volatile.Read(ref _phienBanCache) + "_" + (tenDangNhap ?? "").ToLowerInvariant();
        }

        private static TrangThaiTaiKhoan LayTrangThaiTaiKhoan(string tenDangNhap)
        {
            string khoa = KhoaCache(tenDangNhap);
            object daCo = HttpRuntime.Cache.Get(khoa);
            if (daCo == KhongTonTai) return null;
            if (daCo is TrangThaiTaiKhoan tt) return tt;

            var tk = new KiemTraPA.Web.DataAccess.Cls_sqlTaiKhoan().GetByTenDangNhap(tenDangNhap);
            object giaTri = tk == null ? KhongTonTai : (object)new TrangThaiTaiKhoan
            {
                Id = tk.Id,
                HieuLuc = tk.HieuLuc,
                VaiTro = tk.VaiTro,
                DonViId = tk.DonViId,
                HoTen = tk.HoTen,
                PhaiDoiMatKhau = tk.PhaiDoiMatKhau
            };
            HttpRuntime.Cache.Insert(khoa, giaTri, null, DateTime.UtcNow.Add(ThoiGianCacheTrangThai), System.Web.Caching.Cache.NoSlidingExpiration);
            return giaTri as TrangThaiTaiKhoan;
        }

        /// <summary>Xoa cache trang thai cua 1 tai khoan (sau khi tu doi mat khau).</summary>
        public static void XoaCacheTrangThaiTaiKhoan(string tenDangNhap)
        {
            HttpRuntime.Cache.Remove(KhoaCache(tenDangNhap));
        }

        /// <summary>Lam mat hieu luc cache cua MOI tai khoan (Admin doi vai tro/don vi/khoa/dat lai mat khau).</summary>
        public static void XoaToanBoCacheTrangThai()
        {
            System.Threading.Interlocked.Increment(ref _phienBanCache);
        }

        protected void Application_Error()
        {
            Exception ex = Server.GetLastError();
            if (ex != null)
            {
                Cls_Log.LogWrite("Application_Error: " + ex.ToString());
            }
        }
    }
}
