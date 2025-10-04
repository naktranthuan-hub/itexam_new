using DevExpress.Xpo;
using System.Linq;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{

    public class HomeController : Controller
    {
        UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
            }
            base.Dispose(disposing);
        }
        public ActionResult Index()
        {
            return View();
        }
        public PartialViewResult Content_TrangChu()
        {
            return PartialView();
        }
        public PartialViewResult Content_DangNhap(bool autologin = false)
        {
            return PartialView(autologin);
        }
        public PartialViewResult frmLienHe()
        {
            EmailInfo emailInfo = new EmailInfo();
            emailInfo.sendOK = false;
            return PartialView(emailInfo);
        }
        [Route("dskythi")]
        [CustomAuth("hs")]
        public ActionResult DsKyThi(BagError error)
        {
            return View(error);
        }
        [Route("thongtinhocsinh")]
        [CustomAuth("hs")]
        public ActionResult ThongTinHocSinh()
        {
            ApplicationUser hocsinh = AuthHelper.GetLoggedInUserInfo();
            return View(hocsinh);
        }
        //[Route("lienhe")]
        //public ActionResult LienHe()
        //{
        //    EmailInfo email = new EmailInfo();
        //    return View(email);
        //}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SendMail(EmailInfo model)
        {
            string domain = Request.Url.Host;
            string ipAddress = Request.UserHostAddress;
            if (model.ps.Encrypt() == model.eps)
            {
                if (EmailChecker.CheckEmailExists(model.email) != EmailChecker.ResultOfEmail.EmailExists) { return Json("Không thể gửi liên hệ được"); }
                if (ModelState.IsValid)
                {
                    model.sendOK = false;
                    foreach (var pr in model.GetType().GetProperties())
                    {
                        if (pr.GetValue(model, null) == null) return Json("Thông tin không đầy đủ");
                    }
                    if (model.message.Length <= 10 || model.email.EndsWith(".ru") || model.name.Contains("BAM")) return Json("Thông tin không đầy đủ");

                    EmailProcess.SendEmailThongBaoLienHe(model.email, model.name + ipAddress + domain, message: model.message);
                    EmailProcess.PhanHoiEmailLienHe(model.email, model.name);
                    model.sendOK = true;
                    return Json("OK");
                }
            }
            return Json(false);
            //Tiến hành phản hồi liên hệ bằng cách gửi 1 email với nội dung sẽ phản hồi lại
            //đồng thời gửi đến NAK Team 1 email thông báo nội dung cần phản hồi

            //if (kqKiemTraEmail == EmailChecker.ResultOfEmail.EmailExists)
            //{

            //}
            //else if (kqKiemTraEmail == EmailChecker.ResultOfEmail.EmailDoNotExists)
            //{
            //    return Json("Địa chỉ email không tồn tại! Xin kiểm tra lại.");
            //}
            //else
            //    return Json("Có lỗi xảy ra trong quá trình gửi liên hệ");
        }
        /// <summary>
        /// Kiểm tra mật khẩu của kỳ kiểm tra được nhập vào với mật khẩu của kỳ kiểm tra xem có khớp
        /// </summary>
        /// <param name="text"></param>
        /// <param name="makykt"></param>
        /// <returns></returns>
        public JsonResult CheckPassword(string text, string makykt)
        {
            bool result = false;
            tblKyKT kyKT = unit.Query<tblKyKT>().Where(x => x.MaKyKT.ToString() == makykt.Decrypt()).SingleOrDefault();
            if (kyKT != null)
                result = text == kyKT.MatMa;
            return Json(result, JsonRequestBehavior.AllowGet);
        }
        /// <summary>
        /// Thay đổi mật khẩu đăng nhập
        /// </summary>
        /// <param name="oldPass"></param>
        /// <param name="newPass"></param>
        /// <param name="confirm"></param>
        /// <returns></returns>
        [HttpPost]
        [CustomAuth("hs")]
        public JsonResult ChangePass(string oldPass, string newPass, string confirm)
        {
            // 0 là sai mật khẩu cũ
            // -1 là pass mới nhập lại không khớp
            // 1 thành công
            tblHocSinh hocsinh = unit.Query<tblHocSinh>().Where(x => x.Id == AuthHelper.GetLoggedInUserInfo().Id).SingleOrDefault();
            if (hocsinh == null) return Json(null);
            if (hocsinh.MatKhau != oldPass) return Json(0);
            if (newPass != confirm) return Json(-1);
            hocsinh.MatKhau = newPass;
            hocsinh.DaDangNhap = true;
            hocsinh.Save();
            unit.CommitChanges();
            AuthHelper.GetLoggedInUserInfo().MatKhau = hocsinh.MatKhau;
            return Json(1);
        }

        static string passcode = "", email = "";
        [HttpPost]
        public JsonResult GuiEmailXacNhan(string emailaddress)
        {
            email = emailaddress;
            string noidung = "";
            passcode = EmailProcess.GeneralPassCode(6);
            tblPasscode tblPasscode = new tblPasscode(unit)
            {
                Available = true,
                Passcode = passcode
            };
            tblPasscode.Save(); unit.CommitChanges();
            string path = "~/App_Data/Email.html";
            var fileContent = System.IO.File.ReadAllText(Server.MapPath(path));
            noidung = string.Format(fileContent, emailaddress, passcode);
            bool result = EmailProcess.SendEmail(emailaddress, AuthHelper.GetLoggedInUserInfo().HoTen, "Mã xác nhận", noidung);
            if (result)
            {
                return Json(tblPasscode.Id);
            }
            return Json(0);
        }
        [HttpPost]
        public JsonResult CapNhatEmail(string maxacnhan, int id, int mahocsinh, string email)
        {
            using (UnitOfWork un = new UnitOfWork())
            {
                tblPasscode passcode = un.GetObjectByKey<tblPasscode>(id);
                if (passcode == null) return Json(false);
                if (passcode.Available == false) return Json(false);
                if (passcode.Passcode == maxacnhan)
                {
                    tblHocSinh hocsinh = un.Query<tblHocSinh>().Where(x => x.Id == mahocsinh).SingleOrDefault();
                    hocsinh.Email = email;
                    hocsinh.Save();
                    passcode.Available = false;
                    passcode.Save();
                    un.CommitChanges();
                    AuthHelper.GetLoggedInUserInfo().Email = email;
                    return Json(true);
                }
                return Json(false);
            }
        }
        [HttpPost]
        public JsonResult ResetPassCode(int id)
        {
            string passcode = EmailProcess.GeneralPassCode(10);
            tblPasscode tblPasscode = unit.GetObjectByKey<tblPasscode>(id);
            if (tblPasscode == null) return Json(false);
            tblPasscode.Passcode = passcode;
            tblPasscode.Available = false;
            tblPasscode.Save();
            unit.CommitChanges();
            return Json(true);
        }
    }
    public class EmailVerifyResponse
    {
        public string result { get; set; }
        public string reason { get; set; }
        public string disposable { get; set; }
        public string accept_all { get; set; }
        public string role { get; set; }
        public string free { get; set; }
        public string email { get; set; }
        public string user { get; set; }
        public string domain { get; set; }
        public string mx_record { get; set; }
        public string mx_domain { get; set; }
        public string safe_to_send { get; set; }
        public string did_you_mean { get; set; }
        public string success { get; set; }
        public string message { get; set; }
    }

}