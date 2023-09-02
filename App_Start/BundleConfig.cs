using DevExpress.Web.Mvc.UI;
using DevExpress.XtraPrinting;
using DevExpress.XtraSpreadsheet.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Optimization;

namespace TracNghiemHocSinh {
    
    public class BundleConfig {

        public static void RegisterBundles(BundleCollection bundles) {
            var scriptBundle = new ScriptBundle("~/Scripts/bundle");
            var styleBundle = new StyleBundle("~/Content/bundle");
            var jsBundle = new ScriptBundle("~/bundles/js");
            var jsCore = new ScriptBundle("~/Scripts/jsCore");
            var jsForMainLayout = new ScriptBundle("~/Scripts/jsForMainLayout");
            var cssForMainLayout = new StyleBundle("~/Content/cssForMainLayout");
            var cssForMainLayoutHeader = new StyleBundle("~/Content/cssForMainLayoutHeader");
            var cssBStrapDxLight = new StyleBundle("~/Content/bd");

            jsBundle.Include("~/Scripts/jquery-3.5.1.min.js");
            jsBundle.Include("~/Scripts/bootstrap.min.js");
            jsBundle.Include("~/Content/AdminLTE/dist/js/adminlte.js");

            //JQuery only
            jsCore.Include("~/Scripts/jquery-3.5.1.min.js");
            jsCore.Include("~/Scripts/bootstrap.min.js");

            //JS For Main Layout
            jsForMainLayout.Include("~/Content/assets/js/animation.js");
            jsForMainLayout.Include("~/Content/assets/js/owl-carousel.js");
            jsForMainLayout.Include("~/Content/assets/js/imagesloaded.js");
            jsForMainLayout.Include("~/Content/assets/js/templatemo-custom.js");

            // jQuery
            scriptBundle.Include("~/Scripts/jquery-3.5.1.min.js");

            // Bootstrap
            scriptBundle.Include("~/Scripts/bootstrap.min.js");

            // Bootstrap
            styleBundle.Include("~/Content/vendor/bootstrap/css/bootstrap.min.css");

            // Custom site styles
            styleBundle.Include("~/Content/Site.css");
            cssForMainLayout.Include("~/Content/assets/css/owl.css");
            cssForMainLayout.Include("~/Content/assets/css/animated.css");
            cssForMainLayout.Include("~/Content/all-font-awesome.css");
            cssForMainLayoutHeader.Include("~/Content/assets/css/templatemo-space-dynamic.css");
            cssBStrapDxLight.Include("~/Content/dx.light.css");
            cssBStrapDxLight.Include("~/Content/bootstrap.min.css");
            bundles.Add(scriptBundle);
            bundles.Add(styleBundle);
            bundles.Add(jsBundle);
            bundles.Add(jsCore);
            bundles.Add(jsForMainLayout);
            bundles.Add(cssForMainLayout);
            bundles.Add(cssForMainLayoutHeader);
            bundles.Add(cssBStrapDxLight);

#if !DEBUG
            BundleTable.EnableOptimizations = true;
#endif
        }
    }
    public class NameOfBundles
    {
        public string jsFormat = "<link rel=\"preload\" href=\"{0}\" as=\"script\">";
        public string cssFormat = "<link rel=\"preload\" href=\"{0}\" as=\"style\">";
        /// <summary>
        /// Chỉ có js của JQuery và Bootstrap
        /// </summary>
        public string jsCore
        {
            get { return "~/Scripts/jsCore"; }
        }
        /// <summary>
        /// Có js của JQuery, Bootstrap và AdminLTE
        /// </summary>
        public string jsBundle
        {
            get { return "~/bundles/js"; }
        }
        /// <summary>
        /// Các file js của _Layout.cshtml (layout chính của web)
        /// </summary>
        public string jsForMainLayout
        {
            get { return "~/Scripts/jsForMainLayout"; }
        }
        /// <summary>
        /// CSS của bootstrap và Site.css
        /// </summary>
        public string cssCore
        {
            get { return "~/Content/bundle"; }
        }
        /// <summary>
        /// CSS của boostrap và dx.light
        /// </summary>
        public string cssBStrapDxLight
        {
            get { return "~/Content/bd"; }
        }
        /// <summary>
        /// CSS của các file animated, owl, fontawesome
        /// </summary>
        public string cssForMainLayout
        {
            get { return "~/Content/cssForMainLayout"; }
        }
        /// <summary>
        /// File css của templatemo
        /// </summary>
        public string cssForMainLayoutHeader
        {
            get { return "~/Content/cssForMainLayoutHeader"; }
        }
        /// <summary>
        /// 2 file js của Dev là data và mvc
        /// </summary>
        public string jsDev
        {
            get { return "~/Scripts/DevExtremeBundle"; }
        }
        /// <summary>
        /// File js dx.custom_index.js, sử dụng ở trang chủ
        /// </summary>
        public string jsDevCustom
        {
            get { return "~/Scripts/DevExtremeBundleCustom"; }
        }
        /// <summary>
        /// File js dx.custom_all.js, sử dụng ở những trang khác
        /// </summary>
        public string jsDevCustomAll
        {
            get { return "~/Scripts/DevExtremeBundleAll"; }
        }
        /// <summary>
        /// CSS của Dev trong này có file dx.light
        /// </summary>
        public string cssDev
        {
            get { return "~/Content/DevExtremeBundle"; }
        }
    }
}