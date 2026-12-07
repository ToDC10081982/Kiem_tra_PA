using System.Web.Mvc;
using System.Web.Routing;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Khai bao route cho ung dung. Route mac dinh: Dashboard/Index.
    /// </summary>
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Dashboard", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
