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
                // Seed tai khoan admin/Admin@123 neu bang TaiKhoan dang rong (lan chay dau tien).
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
        /// </summary>
        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            var identity = HttpContext.Current?.User?.Identity as FormsIdentity;
            if (identity == null || !identity.IsAuthenticated) return;

            string vaiTro = ClaimsHelper.VaiTro;
            var roles = string.IsNullOrEmpty(vaiTro) ? new string[0] : new[] { vaiTro };
            var principal = new GenericPrincipal(identity, roles);
            HttpContext.Current.User = principal;
            System.Threading.Thread.CurrentPrincipal = principal;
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
