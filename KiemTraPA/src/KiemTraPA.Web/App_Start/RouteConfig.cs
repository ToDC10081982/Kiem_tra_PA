using System.Web.Mvc;
using System.Web.Routing;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Khai bao route cho ung dung. Route mac dinh: Dashboard/Index.
    /// Cac route api/fa/* (API may-goi-may cho Fault_Analysis, Controllers\FaApiController.cs)
    /// dang ky TRUOC route mac dinh; route mac dinh khong cho goi thang controller FaApi.
    /// </summary>
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            // ---------------------------------------------------------- api/fa (Fault_Analysis)
            routes.MapRoute(
                name: "FaApiHealth",
                url: "api/fa/health",
                defaults: new { controller = "FaApi", action = "Health" });

            routes.MapRoute(
                name: "FaApiHoSoChiTiet",
                url: "api/fa/ho-so/{ma}",
                defaults: new { controller = "FaApi", action = "ChiTiet" },
                constraints: new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute(
                name: "FaApiHoSoDanhSach",
                url: "api/fa/ho-so",
                defaults: new { controller = "FaApi", action = "DanhSach" },
                constraints: new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute(
                name: "FaApiHoSoNap",
                url: "api/fa/ho-so",
                defaults: new { controller = "FaApi", action = "Nap" },
                constraints: new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute(
                name: "FaApiTieuChi",
                url: "api/fa/tieu-chi",
                defaults: new { controller = "FaApi", action = "TieuChi" },
                constraints: new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute(
                name: "FaApiThongKe",
                url: "api/fa/thong-ke",
                defaults: new { controller = "FaApi", action = "ThongKe" },
                constraints: new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute(
                name: "FaApiKiemTraSoBo",
                url: "api/fa/kiem-tra-so-bo",
                defaults: new { controller = "FaApi", action = "KiemTraSoBo" },
                constraints: new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute(
                name: "FaApiKiemTraSoBoKetQua",
                url: "api/fa/kiem-tra-so-bo/{job}",
                defaults: new { controller = "FaApi", action = "KiemTraSoBoKetQua" },
                constraints: new { httpMethod = new HttpMethodConstraint("GET") });

            // Moi duong dan / phuong thuc khac duoi api/fa -> 404 JSON.
            routes.MapRoute(
                name: "FaApiKhac",
                url: "api/fa/{*duongDan}",
                defaults: new { controller = "FaApi", action = "KhongTimThay" });

            // ---------------------------------------------------------- giao dien web
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Dashboard", action = "Index", id = UrlParameter.Optional },
                constraints: new { controller = @"(?!FaApi$).+" }
            );
        }
    }
}
