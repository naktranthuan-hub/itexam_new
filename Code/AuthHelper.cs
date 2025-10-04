using DevExpress.Xpo;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh
{
    public class ApplicationUser : Models.HocSinhModel
    {
        public int mabangdiem;
        public int makykt;
        public string TenTaiKhoan;
        public string tenKyKT;
        public string MonHoc;

        public short hesoBaiKiemTra { get; internal set; }
    }

    public class CustomAuth : AuthorizeAttribute
    {
        private readonly string[] allowedroles;
        public CustomAuth(params string[] roles)
        {
            this.allowedroles = roles;
        }
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var user = httpContext.Session["User"];
            var cookieHocSinh = httpContext.Request.Cookies["HocSinh"];
            var cookieGiaoVien = httpContext.Request.Cookies["GiaoVien"];
            if (user != null)
            {
                if (allowedroles.Contains(((ApplicationUser)user).RoleType))
                    return true;
            }
            if (cookieHocSinh != null)
            {
                //Tiến hành dùng cookie để đăng nhập lại
                HocSinhViewModel model = new HocSinhViewModel()
                {
                    MaTruong = cookieHocSinh["MaTruong"].Decrypt(),
                    HoTen = cookieHocSinh["HoTen"].Decrypt(),
                    Lop = cookieHocSinh["Lop"].Decrypt(),
                    MatKhau = cookieHocSinh["MatKhau"].Decrypt(),
                };
                //Quyết định không hủy Cookie, buột học sinh phải đăng xuất tài khoản
                //Đăng nhập
                AuthHelper.SignIn(model);
                if (allowedroles.Contains(cookieHocSinh["RoleType"]))
                    return true;
            }
            if (cookieGiaoVien != null)
            {
                //Tiến hành dùng cookie để đăng nhập lại
                APIQTGiaoVienViewModel model = new APIQTGiaoVienViewModel()
                {
                    MaTruong = cookieGiaoVien["MaTruong"].Decrypt(),
                    TenTaiKhoan = cookieGiaoVien["TenTaiKhoan"].Decrypt(),
                    MatKhau = cookieGiaoVien["MatKhau"].Decrypt(),
                };
                //Quyết định không hủy Cookie, buột học sinh phải đăng xuất tài khoản
                //Đăng nhập
                AuthHelper.SignIn(model);
                if (allowedroles.Contains(cookieGiaoVien["RoleType"].Decrypt()))
                    return true;
            }
            return false;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (Setting.Debug == true)
            {
                Controllers.HocSinhViewModel hocSinh = new Controllers.HocSinhViewModel
                {
                    HoTen = "Trần Minh Thuận",
                    Id = 17001,
                    Khoi = 6,
                    Lop = "6A1",
                    MaTruong = "nak",
                    STTTrongLop = 0
                };
                AuthHelper.SignDebug(hocSinh);
                return;
            }
            if (filterContext.RequestContext.RouteData.Values["controller"].ToString().Substring(0, 2).ToLower() == "qt")
            {
                //if (filterContext.RequestContext.RouteData.Values["controller"].ToString() == "QTHome")
                //{
                //    filterContext.Result = new RedirectToRouteResult(
                //   new RouteValueDictionary
                //   {
                //        //{"areas","QuanTri" },
                //        { "controller", "QTDangNhap" },
                //        //{ "controller", "QTThongBao" },
                //        { "action", "Index" },
                //        { "returnUrl",filterContext.RequestContext.HttpContext.Request.Url.LocalPath}
                //   });
                //}
                //else
                //{
                filterContext.Result = new RedirectToRouteResult(
               new RouteValueDictionary
               {
                        //{"areas","QuanTri" },
                        { "controller", "QTDangNhap" },
                        //{ "controller", "QTThongBao" },
                        { "action", "Index" },
                        { "returnUrl",filterContext.RequestContext.HttpContext.Request.Url.LocalPath}
               });
                //}
            }
            else
            {
                //HocSinhViewModel hocsinh = new HocSinhViewModel() { AutoPoupLogin = true, };
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary
                    {
                        { "controller", "TaiKhoan" },
                        { "action", "DangNhap" },
                        { "AutoPopupLogin",true}
                    });
            }
        }
    }

    public static class AuthHelper
    {
        public static bool SignDebug(Controllers.HocSinhViewModel hocSinh)
        {
            HttpContext.Current.Session["User"] = CreateUser(hocSinh);  // Mock user data
            return true;
        }
        public static async Task<bool> SignInAsyn(Controllers.APIQTGiaoVienViewModel giaoVienViewModel)
        {
            var users = new XPQuery<tblTaiKhoanGV>(new Session());
            var list = from o in users
                       select o;
            tblTaiKhoanGV loadObject = await list.SingleOrDefaultAsync(x => x.TenTaiKhoan.ToLower() == giaoVienViewModel.TenTaiKhoan.ToLower());
            if (users.Count() == 0) return false;
            if (loadObject == null) return false;
            if (loadObject.MaTruong.MaTruong != giaoVienViewModel.MaTruong) return false;
            if (loadObject.MatKhau == giaoVienViewModel.MatKhau.Encrypt())
            {
                HttpContext.Current.Session["User"] = CreateUser(loadObject);  // Mock user data
                // Thêm cookie lưu thông tin giáo viên
                HttpCookie cookieGiaoVien = new HttpCookie("GiaoVien");
                cookieGiaoVien.Values.Add("TenTaiKhoan", loadObject.TenTaiKhoan.Encrypt());
                cookieGiaoVien.Values.Add("MaTruong", giaoVienViewModel.MaTruong.Encrypt());
                cookieGiaoVien.Values.Add("MatKhau", loadObject.MatKhau.Encrypt());
                cookieGiaoVien.Values.Add("RoleType", loadObject.RoleType.Encrypt()); // Role là giáo viên
                cookieGiaoVien.Expires = DateTime.Now.AddHours(1.5); // Đặt thời gian hết hạn cookie
                HttpContext.Current.Response.Cookies.Add(cookieGiaoVien);

                return true;
            }
            return false;
        }
        public static bool SignIn(Controllers.APIQTGiaoVienViewModel giaoVienViewModel)
        {
            var users = new XPQuery<tblTaiKhoanGV>(new Session());
            var list = from o in users
                       select o;
            tblTaiKhoanGV loadObject = list.SingleOrDefault(x => x.TenTaiKhoan.ToLower() == giaoVienViewModel.TenTaiKhoan.ToLower());
            if (users.Count() == 0) return false;
            if (loadObject == null) return false;
            if (loadObject.MaTruong.MaTruong != giaoVienViewModel.MaTruong) return false;
            if (loadObject.MatKhau == giaoVienViewModel.MatKhau.Encrypt())
            {
                if (HttpContext.Current.Session == null) return false;
                HttpContext.Current.Session["User"] = CreateUser(loadObject);  // Mock user data

                // Thêm cookie lưu thông tin giáo viên
                HttpCookie cookieGiaoVien = new HttpCookie("GiaoVien");
                cookieGiaoVien.Values.Add("TenTaiKhoan", loadObject.TenTaiKhoan.Encrypt());
                cookieGiaoVien.Values.Add("MaTruong", giaoVienViewModel.MaTruong.Encrypt());
                cookieGiaoVien.Values.Add("MatKhau", loadObject.MatKhau.Encrypt());
                cookieGiaoVien.Values.Add("RoleType", loadObject.RoleType.Encrypt()); // Role là giáo viên
                cookieGiaoVien.Expires = DateTime.Now.AddHours(1.5); // Đặt thời gian hết hạn cookie
                HttpContext.Current.Response.Cookies.Add(cookieGiaoVien);

                return true;
            }
            return false;
        }
        public static bool SignIn(Controllers.HocSinhViewModel hocsinh)
        {
            if (hocsinh == null)
                return false;
            var oHS = new XPQuery<tblHocSinh>(new Session()).SingleOrDefault(x => x.HoTen.ToLower() == hocsinh.HoTen.ToLower() && x.Lop == hocsinh.Lop);

            if (oHS == null) return false;
            if (oHS.MaTruong.MaTruong != hocsinh.MaTruong) return false;
            if (oHS.MatKhau == hocsinh.MatKhau)
            {
                //Thêm cookie lưu trữ thông tin học sinh để dùng cho mục đích tự động đăng nhập
                HttpContext.Current.Session["User"] = CreateUser(oHS);
                HttpCookie cookie = new HttpCookie("HocSinh");
                cookie.Values.Add("HoTen", hocsinh.HoTen.Encrypt());
                cookie.Values.Add("Lop", hocsinh.Lop.Encrypt());
                cookie.Values.Add("MaTruong", hocsinh.MaTruong.Encrypt());
                cookie.Values.Add("MatKhau", hocsinh.MatKhau.Encrypt());
                cookie.Values.Add("RoleType", "hs");
                cookie.Expires = DateTime.Now.AddHours(1.5);
                HttpContext.Current.Response.Cookies.Add(cookie);
                return true;
            }

            return false;
        }
        public static void SignOut()
        {
            HttpContext.Current.Session["User"] = null;

            //Hủy cookie của học sinh
            HttpCookie cookie = HttpContext.Current.Request.Cookies["HocSinh"];
            if (cookie != null)
            {
                cookie.Expires = DateTime.Now.AddDays(-1);
                HttpContext.Current.Response.SetCookie(cookie);
            }
            //Hủy cookie của giáo viên
            HttpCookie gvcookie = HttpContext.Current.Request.Cookies["GiaoVien"];
            if (gvcookie != null)
            {
                gvcookie.Expires = DateTime.Now.AddDays(-1);
                HttpContext.Current.Response.SetCookie(gvcookie);
            }
        }
        public static bool IsAuthenticated()
        {
            return GetLoggedInUserInfo() != null;
        }

        public static ApplicationUser GetLoggedInUserInfo()
        {
            if (HttpContext.Current.Session == null || HttpContext.Current.Session["User"] == null ||
                (HttpContext.Current.Request.RawUrl.ToLower() == "/quantri" && ((ApplicationUser)HttpContext.Current.Session["User"]).RoleType == "hs"))
            {
                var cookieHocSinh = HttpContext.Current.Request.Cookies["HocSinh"];
                var cookieGiaoVien = HttpContext.Current.Request.Cookies["GiaoVien"];
                if (cookieHocSinh == null && cookieGiaoVien == null)
                    return null;
                else if (cookieGiaoVien != null)
                {
                    //Tiến hành dùng cookie để đăng nhập lại
                    APIQTGiaoVienViewModel model = new APIQTGiaoVienViewModel()
                    {
                        MaTruong = cookieGiaoVien["MaTruong"].Decrypt(),
                        TenTaiKhoan = cookieGiaoVien["TenTaiKhoan"].Decrypt(),
                        MatKhau = cookieGiaoVien["MatKhau"].Decrypt().Decrypt(),
                    };
                    //Quyết định không hủy Cookie, buột học sinh phải đăng xuất tài khoản
                    //Đăng nhập
                    AuthHelper.SignIn(model);
                }
                else if (cookieHocSinh != null)
                {
                    //Tiến hành dùng cookie để đăng nhập lại
                    HocSinhViewModel model = new HocSinhViewModel()
                    {
                        MaTruong = cookieHocSinh["MaTruong"].Decrypt(),
                        HoTen = cookieHocSinh["HoTen"].Decrypt(),
                        Lop = cookieHocSinh["Lop"].Decrypt(),
                        MatKhau = cookieHocSinh["MatKhau"].Decrypt(),
                    };
                    //Quyết định không hủy Cookie, buột học sinh phải đăng xuất tài khoản
                    //Đăng nhập
                    AuthHelper.SignIn(model);
                }

                return HttpContext.Current.Session["User"] as ApplicationUser;
            }
            return HttpContext.Current.Session["User"] as ApplicationUser;
        }
        /// <summary>
        /// Tạo học sinh mẫu phục vụ cho việc Debug
        /// </summary>
        /// <param name="hocSinh"></param>
        /// <returns></returns>
        private static ApplicationUser CreateUser(Controllers.HocSinhViewModel hocSinh)
        {
            return new ApplicationUser
            {
                Id = hocSinh.Id,
                HoTen = hocSinh.HoTen,
                MaTruong = hocSinh.MaTruong,
                TenTruong = "Nguyễn An Khương",
                RoleType = "hs",
                MatKhau = hocSinh.MatKhau,
                Email = "vf.tmthuan@gmail.com",
                Lop = hocSinh.Lop,
                STTTrongLop = hocSinh.STTTrongLop
            };
        }
        private static ApplicationUser CreateUser(tblHocSinh hocSinh)
        {
            return new ApplicationUser
            {
                Id = hocSinh.Id,
                HoTen = hocSinh.HoTen,
                MaTruong = hocSinh.MaTruong.MaTruong,
                TenTruong = hocSinh.MaTruong.TenTruong,
                RoleType = "hs",
                MatKhau = hocSinh.MatKhau,
                DoiMatKhau = hocSinh.DaDangNhap,
                Email = hocSinh.Email,
                Lop = hocSinh.Lop,
                STTTrongLop = hocSinh.STTTrongLop,
                GamePoint = hocSinh.GamePoint,
            };
        }
        private static ApplicationUser CreateUser(tblTaiKhoanGV taiKhoanGV)
        {
            return new ApplicationUser
            {
                MaTruong = taiKhoanGV.MaTruong.MaTruong,
                TenTruong = taiKhoanGV.MaTruong.TenTruong,
                RoleType = taiKhoanGV.RoleType,
                Email = taiKhoanGV.Email,
                HoTen = taiKhoanGV.TenHienThi,
                TenTaiKhoan = taiKhoanGV.TenTaiKhoan,
                MonHoc = taiKhoanGV.MaMonHoc,
                Id = 168,
            };
        }
    }
}