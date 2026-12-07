using System.Web.Mvc;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Khai bao global filter. HandleErrorAttribute bat exception khong xu ly va
    /// hien thi trang loi than thien (phoi hop voi customErrors trong Web.config).
    /// </summary>
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
