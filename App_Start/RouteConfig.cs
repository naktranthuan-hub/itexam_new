using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace TracNghiemHocSinh {
    public class RouteConfig {
        public static void RegisterRoutes(RouteCollection routes) {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.IgnoreRoute("{resource}.ashx/{*pathInfo}");

            routes.MapRoute("TaiKhoanDN", "DangNhap/{returnUrl}/{param}", new { controller = "TaiKhoan", action = "DangNhap",returnUrl=UrlParameter.Optional, param = UrlParameter.Optional});
            routes.MapRoute("TaiKhoanDX", "DangXuat", new { controller = "TaiKhoan", action = "DangXuat" });
            routes.MapRoute("dskythi", "dskythi", new { controller = "Home", action = "dskythi" });
            routes.MapRoute("lienhe", "lienhe", new { controller = "Home", action = "lienhe" });
            routes.MapRoute(
                name: "thongtinhocsinh",
                url: "thongtinhocsinh",
                defaults: new { controller = "Home", action = "ThongTinHocSinh"}
            );
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
