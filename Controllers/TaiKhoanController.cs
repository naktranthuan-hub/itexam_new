using DevExpress.Xpo;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    public class hocSinhResetPassword
    {
        [Display(Name = "Lớp")]
        public string lop { get; set; }
        [Display(Name = "Mật khẩu")]
        [Required(ErrorMessage = "Không được bỏ trống mật khẩu")]
        public string password { get; set; }
        [Display(Name = "Nhập lại mật khẩu")]
        [Required(ErrorMessage = "Không được bỏ trống nhập lại mật khẩu")]
        [MinLength(8, ErrorMessage = "Mật khẩu ít nhất 8 ký tự")]
        public string confirmPassword { get; set; }
        [Display(Name = "Email")]
        public string email { get; set; }
        [Display(Name = "Họ tên")]
        public string hoten { get; set; }
        public string oldPassword { get; set; }
    }
    public class TaiKhoanController : Controller
    {
        // GET: TaiKhoan
        public ActionResult getNoiDungPopupDangNhap(HocSinhViewModel model)
        {
            if (model == null) model = new HocSinhViewModel();
            return PartialView("_NoiDungPopupDangNhap", model);
        }
        public ActionResult initPopupDangNhap()
        {
            return PartialView("_initPopupDangNhap");
        }

        [Route("TaiKhoanDN")]
        [AllowAnonymous]
        [HttpGet]
        public ActionResult DangNhap(string returnUrl, bool? AutoPopupLogin)
        {
            TempData["AutoPopupLogin"] = AutoPopupLogin;
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Một action kiểm tra việc đăng nhập hệ thống xem có đúng tài khoản hay không
        /// </summary>
        /// <param name="model">Những thông tin của học sinh đang tiến hành đăng nhập được đưa vào đây!</param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        public JsonResult DangNhap(HocSinhViewModel model)
        {
            //Kiểm tra đăng nhập ở đây
            //if (!ModelState.IsValid) return Json(model);
            if (model == null) model = new HocSinhViewModel();
            if (!AuthHelper.SignIn(model))
            {
                model.SaiMatKhau = true;
            }
            else //thông tin đăng nhập đúng
            {
                model.SaiMatKhau = false;
            }
            return Json(model, JsonRequestBehavior.AllowGet);
        }

        [Route("TaiKhoanDX")]
        [AllowAnonymous]
        public ActionResult DangXuat()
        {
            AuthHelper.SignOut();
            return RedirectToAction("Index", "Home");
        }
        [AllowAnonymous]
        public ActionResult ResetPassword(string email, string lop, string hoten, bool doReset = false)
        {
            using (UnitOfWork unit = new UnitOfWork())
            {
                tblHocSinh hocSinh = unit.Query<tblHocSinh>().Where(x => x.Lop.ToLower() == lop.ToLower() && x.HoTen.ToLower() == hoten.ToLower() && x.Email.ToLower() == email.ToLower()).FirstOrDefault();
                if (hocSinh == null)
                {
                    Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                    return Json("Không tìm thấy tài khoản với thông tin được cung cấp!", JsonRequestBehavior.AllowGet);
                }
                else
                {
                    if (!doReset)
                    {
                        string strMessage = "Hãy nhấp vào link bên dưới để được khởi tạo lại mật khẩu </br>";
                        string url = $"{Request.Url}&oldPassword={hocSinh.MatKhau.Encrypt()}&doReset=true";
                        strMessage += $"<a href=\"{url}\">Nhấp vào đây</a>";
                        if (EmailProcess.SendEmail(email, hoten, "Reset mật khẩu", strMessage) == true)
                        {
                            Response.StatusCode = (Int32)System.Net.HttpStatusCode.OK;
                            return Json("OK", JsonRequestBehavior.AllowGet);
                        }
                        else
                        {
                            Response.StatusCode = (Int32)System.Net.HttpStatusCode.BadRequest;
                            return Json("Không thể gửi được email!!!", JsonRequestBehavior.AllowGet);
                        }
                    }
                    else
                    {
                        Response.StatusCode = (Int32)System.Net.HttpStatusCode.OK;
                        return RedirectToAction("ResetPasswordView", new hocSinhResetPassword()
                        {
                            email = email,
                            hoten = hoten,
                            lop = lop,
                            oldPassword = hocSinh.MatKhau.Encrypt(),
                            //confirmPassword="@"
                        });
                    }
                }
            }
        }
        public ActionResult ResetPasswordView(hocSinhResetPassword hocSinh)
        {
            //hocSinhResetPassword hocSinh = new hocSinhResetPassword()
            //{
            //    email = Request["email"],
            //    hoten = Request["hoten"],
            //    lop = Request["lop"]
            //};
            ModelState.Clear();
            return View(hocSinh);
        }
        [HttpPost]
        public ActionResult DoResetPassword(hocSinhResetPassword model)
        {
            if (model.password != model.confirmPassword) ModelState.AddModelError("confirmPassword", "Nhập lại không khớp");
            if (!ModelState.IsValid)
            {
                return View("ResetPasswordView", model);
            }
            using (UnitOfWork unit = new UnitOfWork())
            {
                tblHocSinh hocSinh = unit.Query<tblHocSinh>().Where(x => x.Lop == model.lop && x.HoTen == model.hoten && x.Email == model.email).FirstOrDefault();
                if (hocSinh == null)
                {
                    ModelState.AddModelError("hoten", "Thông tin học sinh không tìm thấy");
                    return View("ResetPasswordView", model);
                }
                if (hocSinh.MatKhau.Encrypt() != model.oldPassword)
                {
                    ModelState.AddModelError("hoten", "Có vấn đề với link từ email");
                    return View("ResetPasswordView", model);
                }
                else hocSinh.MatKhau = model.password;
                unit.Save(hocSinh);
                unit.CommitChanges();
            }
            return RedirectToAction("Index", "Home");
        }
    }
}