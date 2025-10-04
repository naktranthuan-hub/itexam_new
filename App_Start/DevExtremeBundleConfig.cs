using System.Web.Optimization;

namespace TracNghiemHocSinh
{

    public class DevExtremeBundleConfig
    {

        public static void RegisterBundles(BundleCollection bundles)
        {

            var styleBundle = new StyleBundle("~/Content/DevExtremeBundle");
            var scriptBundle = new ScriptBundle("~/Scripts/DevExtremeBundle");
            var jsBundleDevCustom = new ScriptBundle("~/Scripts/DevExtremeBundleCustom");
            var jsBundleDevAll = new ScriptBundle("~/Scripts/DevExtremeBundleAll");

            styleBundle.Include("~/Content/dx.light.css");

            scriptBundle.Include("~/Scripts/aspnet/dx.aspnet.mvc.js");
            scriptBundle.Include("~/Scripts/aspnet/dx.aspnet.data.js");

            jsBundleDevAll.Include("~/Scripts/dx.web.js");
            jsBundleDevAll.Include("~/Scripts/aspnet/dx.aspnet.mvc.js");
            jsBundleDevAll.Include("~/Scripts/aspnet/dx.aspnet.data.js");

            jsBundleDevCustom.Include("~/Scripts/dx.custom_index.js");


            bundles.Add(styleBundle);
            bundles.Add(scriptBundle);
            bundles.Add(jsBundleDevCustom);
            bundles.Add(jsBundleDevAll);
#if !DEBUG
            BundleTable.EnableOptimizations = true;
#endif
        }
    }
}