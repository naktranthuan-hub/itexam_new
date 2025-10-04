using DevExpress.Xpo;
using Microsoft.Ajax.Utilities;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    public class QTDangNhapController : Controller
    {
        // GET: QuanTri/QTDangNhap
        [AllowAnonymous]
        public ActionResult Index()
        {
            return View(new APIQTGiaoVienViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<ActionResult> Index(APIQTGiaoVienViewModel model)
        {
            if (model.MatKhau.IsNullOrWhiteSpace() || model.TenTaiKhoan.IsNullOrWhiteSpace() || model.MatKhau.IsNullOrWhiteSpace())
            {
                return View(model);
            }
            else
            {
                if (await AuthHelper.SignInAsyn(model))
                {
                    HttpCookie cookie = new HttpCookie("User");
                    string lopDay = JsonConvert.SerializeObject(unit.Query<tblLop>().Where(x => x.TenTaiKhoan.TenTaiKhoan == model.TenTaiKhoan).Select(x => x.Khoi.ToString()).Distinct().ToList());
                    cookie.Values.Add("MaTruong", model.MaTruong);
                    cookie.Values.Add("RoleType", ((ApplicationUser)HttpContext.Session["user"]).RoleType);
                    cookie.Values.Add("MonHoc", ((ApplicationUser)HttpContext.Session["user"]).MonHoc);
                    cookie.Values.Add("LopDay", lopDay);
                    cookie.Expires = DateTime.Now.AddHours(24);
                    Response.Cookies.Add(cookie);
                    return RedirectToAction("Index", "QTHome");
                }
                else
                {
                    ModelState.AddModelError("WrongPass", "Sai thông tin đăng nhập");
                    return View(model);
                }
            }
        }
        public JsonResult DangXuat()
        {
            AuthHelper.SignOut();
            return Json("done", JsonRequestBehavior.AllowGet);
        }
        [AllowAnonymous]
        public ActionResult QuenMatKhau()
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
            string pass = "1".Encrypt();
            string strSQL = $"Update tblTaiKhoanGV set MatKhau='{pass}' where TenTaiKhoan='{tenTaiKhoan}'; ";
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
        private UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}