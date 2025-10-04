using DevExpress.Xpo;
using System;
using System.Linq;
using System.Web.Mvc;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.CDHocMon.Controllers
{
    public class CD_TaiKhoanController : Controller
    {
        private UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
            }
            base.Dispose(disposing);
        }
        [Route("CD_DangNhap")]
        // GET: CDHocMon/TaiKhoan
        public ActionResult DangNhap()
        {
            return View();
        }
        public ActionResult KetThuc()
        {
            return View();
        }
        [Route("CD_DangNhap")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(CD_DangNhapViewModel form)
        {
            if (!ModelState.IsValid) return View(form);
            CD_tblTaiKhoan model = unit.Query<CD_tblTaiKhoan>().Where(x => x.TaiKhoan == form.TaiKhoan && x.MatKhau == form.MatKhau).SingleOrDefault();
            if (model != null)
            {
                TempData["taiKhoan"] = new CD_tblTaiKhoanViewModel
                {
                    IdTaiKhoan = model.IdTaiKhoan,
                    SoDienThoai = model.SoDienThoai,
                    TaiKhoan = model.TaiKhoan,
                    DonVi = model.DonVi,
                    HoTen = model.HoTen,
                };
                //Kiểm tra thời gian làm bài có phú hợp
                if (DateTime.Now < DateTime.Parse("01/Dec/2024 07:30:00") || DateTime.Now > DateTime.Parse("07/Dec/2024 11:30:00"))
                {
                    return RedirectToAction("KetThuc");
                }
                return RedirectToAction("Index", "BaiLam");

            }
            else
            {
                ModelState.AddModelError("WrongPass", "Tài khoản/Mật khẩu không đúng.");
                return View(form);
            }
        }
        [Route("CD_DangKy")]
        public ActionResult DangKy()
        {
            return View();
        }
        [Route("CD_DangKy")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(CD_tblTaiKhoanViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }
            if (form.MatKhau != form.NhapLaiMatKhau)
            {
                ModelState.AddModelError("NhapLaiMatKhau", "Không trùng khớp mật khẩu");
                return View(form);
            }
            //Kiểm tra trùng số điện thoại
            int tk = unit.Query<CD_tblTaiKhoan>().Where(x => x.SoDienThoai == form.SoDienThoai).Count();
            if (tk > 0)
            {
                ModelState.AddModelError("SoDienThoai", "Số điện thoại đã được sử dụng");
                return View(form);
            }
            tk = unit.Query<CD_tblTaiKhoan>().Where(x => x.TaiKhoan == form.TaiKhoan).Count();
            if (tk > 0)
            {
                ModelState.AddModelError("TaiKhoan", "Tài khoản đã được sử dụng");
                return View(form);
            }
            var model = new CD_tblTaiKhoan(unit);
            model.TaiKhoan = form.TaiKhoan;
            model.MatKhau = form.MatKhau;
            model.SoDienThoai = form.SoDienThoai;
            model.Email = form.Email;
            model.HoTen = form.HoTen;
            model.DonVi = form.DonVi;
            model.Save();
            unit.CommitChanges();
            return RedirectToAction("DangNhap");
        }
        public PartialViewResult QuenMatKhau()
        {
            return PartialView();
        }
        [HttpGet]
        [AllowAnonymous]
        [MTAThread]
        public JsonResult SendPasscode(string email)
        {
            int id;

            tblPasscode passcode = new tblPasscode(unit)
            {
                Available = true,
                Passcode = EmailProcess.GeneralPassCode(6),
            };

            EmailChecker emailChecker = new EmailChecker();
            if (emailChecker.chkEmailExist(email) == EmailChecker.ResultOfEmail.EmailExists)
            {
                passcode.Save();
                unit.CommitChanges();
                EmailProcess.SendEmail(email, "Thuận", "Mật mã khởi tạo lại mật khẩu tài khoản", $"Mật mã dùng để khởi tạo lại mật khẩu: <b>{passcode.Passcode}</b>");
                id = passcode.Id;
            }
            else
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json($"Không tìm thấy địa chỉ email {email}!", JsonRequestBehavior.AllowGet);
            }
            return Json(id, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult CheckPasscode(string id, string code)
        {
            tblPasscode passcode = unit.GetObjectByKey<tblPasscode>(id.ToInt32());
            if (passcode == null)
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json($"Không tìm thấy mã ID_PASSCODE {id}!", JsonRequestBehavior.AllowGet);
            }
            else
            {
                if (passcode.Available != true)
                {
                    Response.StatusCode = (Int32)System.Net.HttpStatusCode.Conflict;
                    return Json($"Mã ID_PASSCODE <b>{code}</b> đã hết hạn", JsonRequestBehavior.AllowGet);
                }
                else
                {
                    if (passcode.Passcode == code)
                    {
                        SetUnavalible(id);
                        return Json("OK", JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                        return Json($"Mật mã <b>{code}</b> bị sai", JsonRequestBehavior.AllowGet);
                    }
                }
            }
        }
        [HttpPost]
        public JsonResult ResetPassword(string tenTaiKhoan)
        {
            string pass = "1";
            string strSQL = $"Update CD_tblTaiKhoan set MatKhau='{pass}' where TaiKhoan='{tenTaiKhoan}'; ";
            try
            {
                unit.ExecuteNonQuery(strSQL);
                return Json("OK");
            }
            catch (Exception ex)
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json(ex.Message);
            }
        }
        [HttpPost]
        public void SetUnavalible(string idPassCode)
        {
            string strSQL = $"Update tblPasscode set Available=0 where Id={idPassCode}";
            unit.ExecuteNonQuery(strSQL);
        }
        public class CD_DangNhapViewModel
        {
            public string TaiKhoan { get; set; }
            public string MatKhau { get; set; }
        }
    }
}