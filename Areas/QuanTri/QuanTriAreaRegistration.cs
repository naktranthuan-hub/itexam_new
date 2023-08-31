using System.Web.Mvc;

namespace TracNghiemHocSinh.Areas.QuanTri
{
    public class QuanTriAreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "QuanTri";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "QTHome",
                "QuanTri",
                new { controller = "QTHome", action = "Index" }
                );
            context.MapRoute(
                "QuanTri_default",
                "QuanTri/{controller}/{action}/{id}",
                new { action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}