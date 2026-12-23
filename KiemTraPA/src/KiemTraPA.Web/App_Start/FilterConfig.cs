using System;
using System.Web.Mvc;
using KiemTraPA.Web.Helpers;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Khai bao global filter. HandleErrorAttribute bat exception khong xu ly va
    /// hien thi trang loi than thien Views/Shared/Error.cshtml (phoi hop voi
    /// customErrors mode="On" trong Web.config - khong lo stack trace cho nguoi dung).
    /// </summary>
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new BatBuocDoiMatKhauFilter());
        }
    }

    /// <summary>
    /// C2 (ra soat 2026-12-23): tai khoan co TaiKhoan.PhaiDoiMatKhau = 1 (admin tao lan dau,
    /// hoac vua bi Admin dat lai mat khau) chi duoc vao Account/DoiMatKhau va Account/Logout;
    /// moi action khac bi chuyen huong (AJAX/JSON: tra 403 kem thong bao). Chi ap dung cho
    /// nguoi dung dang nhap bang Forms (khong anh huong API dung khoa rieng).
    /// </summary>
    public class BatBuocDoiMatKhauFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var http = filterContext.HttpContext;
            if (http?.User?.Identity == null || !http.User.Identity.IsAuthenticated) return;
            if (!(http.User.Identity is System.Web.Security.FormsIdentity)) return;
            if (!ClaimsHelper.PhaiDoiMatKhau) return;

            string controller = filterContext.ActionDescriptor.ControllerDescriptor.ControllerName;
            string action = filterContext.ActionDescriptor.ActionName;
            if (string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(action, "DoiMatKhau", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(action, "Login", StringComparison.OrdinalIgnoreCase)))
                return;

            if (http.Request.IsAjaxRequest())
            {
                http.Response.StatusCode = 403;
                filterContext.Result = new JsonResult
                {
                    Data = new { success = false, message = "Bạn phải đổi mật khẩu trước khi tiếp tục." },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                return;
            }

            filterContext.Result = new RedirectToRouteResult(
                new System.Web.Routing.RouteValueDictionary(new { controller = "Account", action = "DoiMatKhau" }));
        }
    }
}
