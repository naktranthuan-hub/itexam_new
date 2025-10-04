using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using Microsoft.Owin.Security.Provider;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("gv", "totruong", "bgh")]
    public class QTBangDiemController : Controller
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
        // GET: QuanTri/QTBangDiem
        public ActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Lấy thông tin bảng điểm theo lớp và kỳ kiểm tra
        /// </summary>
        /// <param name="maKyKT"></param>
        /// <param name="tenLop"></param>
        /// <param name="tenTaiKhoan"></param>
        /// <returns></returns>
        [HttpGet]
        public ActionResult GetBangDiem(string maKyKT, string tenLop, string tenTaiKhoan)
        {
            if (maKyKT == null && tenLop == null) return PartialView();
            if (maKyKT == "" && tenLop == "")
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.BadRequest;
                return Content("Kỳ kiểm tra vẫn chưa được chọn!");
            }
            string strSQL = $"GetBangDiemByLop_MaKyKT_pro '{tenLop}', '{maKyKT}'";
            if (AuthHelper.GetLoggedInUserInfo().RoleType == "bgh" && tenLop == "") strSQL = $"[GetBangDiemBy_MaKyKT__BGH_pro] '{AuthHelper.GetLoggedInUserInfo().MaTruong}', '{maKyKT}'";
            else if (maKyKT != null && tenLop == "")
                strSQL = $"GetBangDiemByGV_MaKyKT_pro '{tenTaiKhoan}','{maKyKT}'";
            SelectedData data = new SelectedData();
            data = unit.ExecuteQueryWithMetadata(strSQL);
            List<TracNghiemHocSinh.Controllers.BangDiemWithFilterViewModel> bangdiem = data.CastTo<TracNghiemHocSinh.Controllers.BangDiemWithFilterViewModel>();
            return PartialView(bangdiem);
        }
        /// <summary>
        /// Lấy toàn bộ thông tin bảng điểm PIVOT theo tên kỳ kiểm tra
        /// </summary>
        /// <param name="tenLop"></param>
        /// <param name="tenTaiKhoan"></param>
        /// <param name="maTruong"></param>
        /// <returns></returns>
        public ActionResult GetAllBangDiem(string tenLop, string tenTaiKhoan, string maTruong)
        {
            if (tenLop == null && tenTaiKhoan == null) return PartialView();
            string strSQL = $"GetDataBangDiem '{maTruong}','{tenTaiKhoan}', '{tenLop}'";
            if (string.IsNullOrEmpty(tenLop))
            {
                strSQL = $"GetDataBangDiem '{maTruong}','{tenTaiKhoan}'";
            }
            SelectedData data = new SelectedData();
            data = unit.ExecuteQueryWithMetadata(strSQL);

            return Json(new { data = data.SelectDataToString(), columnHeader = data.SelectDataToString(true) }, JsonRequestBehavior.AllowGet);
        }
        //columnHeader= data.ResultSet[0].Rows.Select(x => x.Values) 
        public JsonResult GetColumnHeader(string tenLop, string tenTaiKhoan, string maTruong)
        {
            if (tenLop == null && tenTaiKhoan == null) return null;
            string strSQL = $"GetDataBangDiem '{maTruong}','{tenTaiKhoan}', '{tenLop}'";
            if (string.IsNullOrEmpty(tenLop))
            {
                strSQL = $"GetDataBangDiem '{maTruong}','{tenTaiKhoan}'";
            }
            SelectedData data = new SelectedData();
            data = unit.ExecuteQueryWithMetadata(strSQL);
            return Json(data.SelectDataToString(true));
        }
        [HttpPost]
        public PartialViewResult GetDataChiTietBangDiem(string maHocSinh, string tenKyKT)
        {
            //string strSQL = $"GetChiTietBangDiemByHS_TenKyKT {maHocSinh},N'{tenKyKT}'";
            //SelectedData data = unit.ExecuteQueryWithMetadata(strSQL);
            int maKyKT = unit.ExecuteScalar($"Select MaKyKT From tblKyKT where TenKyKT like N'{tenKyKT}'").ToInt32();
            List<ChiTietBangDiemModel> chiTietBangDiems = unit.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem.HocSinh.ToString() == maHocSinh && x.MaKyKT == maKyKT)
                .Select(x => new ChiTietBangDiemModel
                {
                    NoiDung = x.MaCauHoi.quizType==(int)QuizType.TrueFalse?x.MaCauHoi.getTextFromDapAn():x.MaCauHoi.NoiDung,
                    DapAnHocSinhChon = XuLy.ngatDong(x.MaCauHoi, x.DapAnHocSinhChon),
                    DapAn = XuLy.ngatDong(x.MaCauHoi, XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak)),
                    Dung_Sai = x.HoanThanh,
                    HoTen = x.MaBangDiem.HocSinh.HoTen,
                    MaBangDiem = x.MaBangDiem.MaBangDiem,
                    ThoiGianNopBai = x.MaBangDiem.TenMayTinh,
                }).ToList();
            //var dt =data.CastTo<ChiTietBangDiemModel>();
            return PartialView(chiTietBangDiems);
        }
        [HttpGet]
        public PartialViewResult GetDataChiTietBangDiem(int maBangDiem)
        {
            //string strSQL = $"GetChiTietBangDiemByHS_TenKyKT {maHocSinh},N'{tenKyKT}'";
            //SelectedData data = unit.ExecuteQueryWithMetadata(strSQL);
            List<ChiTietBangDiemModelEx> chiTietBangDiems = unit.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem.MaBangDiem == maBangDiem)
                .Select(x => new ChiTietBangDiemModelEx
                {
                    NoiDung = x.MaCauHoi.quizType == (int)QuizType.TrueFalse ? x.MaCauHoi.getTextFromDapAn() : x.MaCauHoi.NoiDung,
                    DapAnHocSinhChon = XuLy.ngatDong(x.MaCauHoi, x.DapAnHocSinhChon),
                    DapAn = XuLy.ngatDong(x.MaCauHoi, XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak)),
                    Dung_Sai = x.HoanThanh,
                    HoTen = x.MaBangDiem.HocSinh.HoTen,
                    MaBangDiem = x.MaBangDiem.MaBangDiem,
                    ThoiGianNopBai = x.MaBangDiem.TenMayTinh,                    
                    Image = x.MaCauHoi.NoiDungPicPath
                }).ToList();
            //var dt =data.CastTo<ChiTietBangDiemModel>();
            return PartialView(chiTietBangDiems);
        }
        [HttpGet]
        public JsonResult LamBaiLai(int maBangDiem)
        {

            try { SprocHelper.ExecLamBaiLai(unit, maBangDiem); return Json(true, JsonRequestBehavior.AllowGet); }
            catch (Exception ex)
            {

                return Json(ex, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public async Task<JsonResult> XuLyTinhDiem(int maBangDiem)
        {
            double diembailam = 0.0;
            List<tblChiTietBangDiem> chiTietBangDiem = unit.Query<tblChiTietBangDiem>()
                        .Where(x => x.MaBangDiem.MaBangDiem == maBangDiem).ToList();

            if (chiTietBangDiem == null) return Json(new ChiTietChamDiem());
            List<noiDungDaChamDiem> noiDungDaChamDiems = new List<noiDungDaChamDiem>();
            double diem1Cau = (double)decimal.Round((decimal)10 / chiTietBangDiem.Count(), 2, MidpointRounding.AwayFromZero);
            try
            {
                foreach (tblChiTietBangDiem chiTiet in chiTietBangDiem)
                {//tiến hành kiểm tra đáp án của tất cả các câu hỏi được trả lời
                    noiDungDaChamDiem noiDungChamDien = chiTiet.KiemTraDapAn(1);
                    chiTiet.HoanThanh = noiDungChamDien.dung_sai;
                    chiTiet.DiemChiTiet = noiDungChamDien.dung_sai == true ? diem1Cau : 0;

                    noiDungDaChamDiems.Add(chiTiet.KiemTraDapAn(1));
                }
                double soLuongCauDung = noiDungDaChamDiems.Where(x => x.dung_sai == true).Count();
                diembailam = soLuongCauDung * diem1Cau;
                int heso = unit.ExecuteScalar($"select Distinct HeSo from tblkykt k,tblChiTietBangDiem c where k.MaKyKT = c.MaKyKT and c.MaBangDiem={maBangDiem}").ToInt32();

                diembailam = XuLy.LamTronDiem((decimal)diembailam, heso);
                tblBangDiem bangDiem = unit.GetObjectByKey<tblBangDiem>(maBangDiem);
                bangDiem.DaHoanThanh = true;
                bangDiem.SoLanLamBai = bangDiem.MaKyKT.HeSo > 0 ? 1 : bangDiem.SoLanLamBai + 1;
                bangDiem.Diem = diembailam;
                try
                {
                    await unit.CommitChangesAsync();
                    //_uow.Dispose();
                    return Json(diembailam, JsonRequestBehavior.AllowGet);
                }
                catch
                {
                    return Json(-1);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return Json(new ChiTietChamDiem());
            }
        }
    }

}
public class ChiTietBangDiemModel
{
    public string NoiDung { get; set; }
    public string DapAnHocSinhChon { get; set; }
    public string DapAn { get; set; }
    public bool Dung_Sai { get; set; }
    public string HoTen { get; set; }
    public int MaBangDiem { get; set; }
    [Display(Name = "Thời gian nộp bài")]
    public string ThoiGianNopBai { get; set; }
}
public class ChiTietBangDiemModelEx : ChiTietBangDiemModel
{
    public string Image { get; set; }
    public double Diem { get; set; }
}