using System.Web.Mvc;

namespace TracNghiemHocSinh.Areas.CDHocMon
{
    public class CDHocMonAreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get
            {
                return "CDHocMon";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "CD_DangNhap",
                "HLHPN/DangNhap",
                new { action = "DangNhap", controller = "CD_TaiKhoan", id = UrlParameter.Optional }
                );
            context.MapRoute(
                "CD_KetThuc",
                "HLHPN/KetThuc",
                new { action = "KetThuc", controller = "CD_TaiKhoan", id = UrlParameter.Optional }
                );
            context.MapRoute(
                "CD_DangKy",
                "HLHPN/DangKy",
                new { action = "DangKy", controller = "CD_TaiKhoan", id = UrlParameter.Optional }
                );
            context.MapRoute(
                "CD_BaiLam",
                "HLHPN/BaiLam",
                new { action = "Index", controller = "BaiLam", id = UrlParameter.Optional }
                );
            context.MapRoute(
                "CD_BaiLam_ThongBao",
                "HLHPN/DaLamBai",
                new { action = "ThongBaoDaLamBai", controller = "BaiLam", id = UrlParameter.Optional }
                );
            context.MapRoute(
                "CDHocMon_default",
                "HLHPN/{controller}/{action}/{id}",
                new { action = "DangNhap", controller = "CD_TaiKhoan", id = UrlParameter.Optional }
            );
        }
    }
}