using DevExpress.Utils;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    public class QTHomeController : Controller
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
        // GET: QuanTri/QTHome
        [Route(Name = "QuanTri")]
        [CustomAuth(new string[] { "gv", "totruong" })]
        public ActionResult Index()
        {
            return View();
        }
        [CustomAuth("gv", "totruong")]
        public ActionResult ChangePass()
        {
            return PartialView();
        }
        [CustomAuth("gv", "totruong")]
        public ActionResult HocSinhChuaKiemTra_Summary()
        {
            ApplicationUser infoGV = AuthHelper.GetLoggedInUserInfo();
            //if (infoGV == null) { infoGV = new ApplicationUser(); infoGV.MaTruong = "nak"; infoGV.TenTaiKhoan = "tranthuan"; }
            string sql = "SELECT ROW_NUMBER() OVER (ORDER BY Lop) AS STT,Lop, count(*) as TongSo " +
                         $"FROM GetThongTinHocSinhChuaLamBai('{infoGV.MaTruong}','{infoGV.TenTaiKhoan}','') " +
                         "Group by Lop Order by lop";
            Task<SelectedData> selectedData = unit.ExecuteQueryWithMetadataAsync(sql);
            List<HocSinhChuaKiemTra_Summary> data = selectedData.Result.CastTo<HocSinhChuaKiemTra_Summary>();
            if (data.Count > 0)
                return PartialView(data);
            else
                return PartialView();
        }
        [CustomAuth("gv", "totruong")]
        public ActionResult HocSinhChuaKiemTra_Detail(string lop)
        {
            ApplicationUser infoGV = AuthHelper.GetLoggedInUserInfo();
            //if (infoGV == null) { infoGV = new ApplicationUser(); infoGV.MaTruong = "nak"; infoGV.TenTaiKhoan = "tranthuan"; }
            string sql = "SELECT ROW_NUMBER() OVER(ORDER BY TenKyKT) AS STT, Lop, HoTen as HoTenHS, TenKyKT, MatMa " +
                         $"FROM GetThongTinHocSinhChuaLamBai('{infoGV.MaTruong}','{infoGV.TenTaiKhoan}','{lop}') " +
                         "GROUP By Lop, STTTrongLop, HoTen, TenKyKT, MatMa ORDER BY TenKyKT";
            Task<SelectedData> selectedData = unit.ExecuteQueryWithMetadataAsync(sql);
            List<HocSinhChuaKiemTra_Detail> data = selectedData.Result.CastTo<HocSinhChuaKiemTra_Detail>();
            return PartialView(data);
        }
        [CustomAuth("gv","totruong")]
        [HttpGet]
        public JsonResult exec_ChangePass(string oldPass, string newPass, string confirm,string tenTaiKhoan)
        {
            // 0 là sai mật khẩu cũ
            // -1 là pass mới nhập lại không khớp
            // 1 thành công
            tblTaiKhoanGV gV = unit.Query<tblTaiKhoanGV>().Where(x => x.TenTaiKhoan == tenTaiKhoan).SingleOrDefault();
            if (gV == null)
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json($"Không tìm thấy tài khoản <b style=\"color: red;\">{tenTaiKhoan}</b>",JsonRequestBehavior.AllowGet);
            }
            if (gV.MatKhau != oldPass.Encrypt())
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json("Mật khẩu cũ không đúng!!!", JsonRequestBehavior.AllowGet);
            }
            if (newPass != confirm)
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.NotFound;
                return Json("Mật khẩu mới không giống nhau!!!", JsonRequestBehavior.AllowGet);
            }
            gV.MatKhau = newPass.Encrypt();
            gV.Save();
            unit.CommitChanges();
            Response.StatusCode = (Int32)System.Net.HttpStatusCode.OK;
            return Json($"Đã đổi mật khẩu thành công</br><b style=\"color:red;\">{newPass}</b>", JsonRequestBehavior.AllowGet);
        }
    }
    public class HocSinhChuaKiemTra_Summary
    {
        public Int64 STT { get; set; }
        public string Lop { get; set; }
        public Int64 TongSo { get; set; }
    }
    public class HocSinhChuaKiemTra_Detail
    {
        public Int64 STT { get; set;}
        public string Lop { get; set;}
        public string HoTenHS { get; set;}
        public string TenKyKT { get; set; }
        public string MatMa { get; set; }
    }
}