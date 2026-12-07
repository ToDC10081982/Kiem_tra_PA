using System.Web.Optimization;

namespace KiemTraPA.Web
{
    /// <summary>
    /// Bundle CHI gom cac file tu viet rieng cua he thong:
    /// - Content/site.css (CSS dung chung: badge mau muc vi pham, sidebar, card, KPI...)
    /// - Scripts/site-shared.js (showToast, loadingOverlay, ajax helper AntiForgeryToken)
    /// Tat ca thu vien ngoai (Bootstrap, Chart.js, DataTables, Select2, jQuery) nhung
    /// qua CDN truc tiep trong _Layout.cshtml, KHONG bundle o day (khong can NuGet,
    /// khong build thu duoc trong moi truong phat trien nay).
    /// </summary>
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new StyleBundle("~/bundles/site-css").Include(
                      "~/Content/site.css"));

            bundles.Add(new ScriptBundle("~/bundles/site-shared").Include(
                      "~/Scripts/site-shared.js"));

            // Tat chan Optimizations luc dev de de debug CSS/JS; bat len khi deploy production
            BundleTable.EnableOptimizations = false;
        }
    }
}
