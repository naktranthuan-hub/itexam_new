using DevExpress.Xpo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.CDHocMon.Controllers
{
    [Route("CD_BaiLam")]
    public class BaiLamController : Controller
    {
        static Random rnd = new Random();
        private UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
            }
            base.Dispose(disposing);
        }
        // GET: CDHocMon/BaiLam
        public ActionResult Index()
        {
            string strSQL = "Select top 30 Row_Number() Over (order by NewID()) as STT, CD_tblCauHoi.* From CD_tblCauHoi WHERE cuocthi=N'CBH'";
            // Retrieve the taiKhoan data from TempData
            CD_tblTaiKhoanViewModel taikhoan = TempData["taiKhoan"] as CD_tblTaiKhoanViewModel;
            //Kiểm tra thông tin bài làm
            if (taikhoan == null || taikhoan.IdTaiKhoan == 0) return RedirectToAction("DangNhap", "CD_TaiKhoan");

            ThongTinBaiLam baiLam = new ThongTinBaiLam()
            {
                ThoiGianLamBai = 1800, //25 phút
                TongSoCauHoi = 30,
                DonVi = taikhoan.DonVi,
                HoTen = taikhoan.HoTen
            };
            //Kiểm tra thông tin bài làm đã có làm hay chưa
            List<CD_tblDiemViewModel> diem = unit.ExecuteQueryWithMetadata($"Select * From CD_tblDiem Where IdTaiKhoan = {taikhoan.IdTaiKhoan}").CastTo<CD_tblDiemViewModel>();
            if (diem.Count() > 0) //nếu đã có thông tin bảng điểm
            {
                if (diem[0].HoanThanh == true) //nếu đã hoàn thành bài làm
                {//thì chuyển tới thông báo đã làm bài rồi,
                    TempData["diemThi"] = diem[0].Diem.ToString();
                    return RedirectToAction("ThongBaoDaLamBai");
                }
                else//ngược lại là chưa làm bài xong
                {//tiến hành lấy thông tin mới cho lần làm bài này

                    baiLam.lstCauHoi = unit.ExecuteQueryWithMetadata(strSQL).CastTo<CD_tblCauHoiViewModel>();

                    //trước đó xử lý xóa thông tin bài làm cũ
                    strSQL = $"Delete CD_tblChiTiet Where IdDiem={diem[0].IdDiem}";
                    unit.ExecuteNonQuery(strSQL);

                    strSQL = "INSERT INTO CD_tblChiTiet(IdDiem, IdCauHoi, LuaChon, Dung) ";
                    strSQL += "VALUES ";
                    //Get thông tin bài làm
                    //Thực hiện lệnh để tạo ra chi tiết của điểm
                    foreach (CD_tblCauHoiViewModel cauHoi in baiLam.lstCauHoi)
                    {
                        strSQL += $"({diem[0].IdDiem},{cauHoi.IdCauHoi},'@@Chưa trả lời',0), ";
                    }
                    strSQL = strSQL.Left(strSQL.Length - 2);
                    unit.ExecuteNonQuery(strSQL);
                    strSQL = $"Select * From CD_tblChiTiet Where IdDiem={diem[0].IdDiem}";
                    baiLam.lstChiTiet = unit.ExecuteQueryWithMetadata(strSQL).CastTo<CD_tblChiTietViewModel>();

                    baiLam.IdDiem = diem[0].IdDiem;

                }
            }
            else
            {
                //thực hiện tạo bảng điểm mới
                CD_tblDiem tbldiem = new CD_tblDiem(unit)
                {
                    Diem = -1,
                    HoanThanh = false,
                    IdTaiKhoan = unit.GetObjectByKey<CD_tblTaiKhoan>(taikhoan.IdTaiKhoan),
                    ThoiGianBatDau = DateTime.Now,
                    ThoiGianKetThuc = DateTime.Now.AddSeconds(1800),
                    DuDoan = 0
                };
                tbldiem.Save();
                unit.CommitChanges();

                baiLam.lstCauHoi = unit.ExecuteQueryWithMetadata(strSQL).CastTo<CD_tblCauHoiViewModel>();

                strSQL = "INSERT INTO CD_tblChiTiet(IdDiem, IdCauHoi, LuaChon, Dung) ";
                strSQL += "VALUES ";
                //Get thông tin bài làm
                //Thực hiện lệnh để tạo ra chi tiết của điểm
                foreach (CD_tblCauHoiViewModel cauHoi in baiLam.lstCauHoi)
                {
                    strSQL += $"({tbldiem.IdDiem},{cauHoi.IdCauHoi},N'@@Chưa trả lời',0), ";
                }
                strSQL = strSQL.Left(strSQL.Length - 2);
                unit.ExecuteNonQuery(strSQL);
                strSQL = $"Select * From CD_tblChiTiet Where IdDiem={tbldiem.IdDiem}";
                baiLam.lstChiTiet = unit.ExecuteQueryWithMetadata(strSQL).CastTo<CD_tblChiTietViewModel>();
            }
            foreach (CD_tblCauHoiViewModel cauHoi in baiLam.lstCauHoi)
            {
                List<string> dapans = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi2, cauHoi.TraLoi3, cauHoi.TraLoi4 };
                List<string> dapansSaukhidoi = new List<string>();

                int ind = 1;
                while (dapans.Count > 0)
                {
                    int index = rnd.Next(0, dapans.Count);
                    cauHoi.GetType().GetProperty("TraLoi" + (ind++)).SetValue(cauHoi, dapans[index]);
                    dapans.RemoveAt(index);
                }
            }
            return View(baiLam);
        }
        [HttpPost]
        [ValidateInput(false)]
        [ActionName("ChamDiem")]
        public async Task<JsonResult> chamDiem(int tongSoDuDoan, List<CD_tblChiTietViewModel> chiTietBangDiems)
        {
            int maBangDiem = chiTietBangDiems[0].IdDiem.HasValue ? (int)chiTietBangDiems[0].IdDiem : 0;
            //Xử lý cập nhật dữ liệu lần cuối cùng để chuẩn bị cho việc tính điểm
            await capNhatDuLieuBaiLam(maBangDiem, chiTietBangDiems);

            //Tiến hành kiểm tra đáp án học sinh chọn
            List<CD_tblChiTiet> chiTietBangDiem = unit.Query<CD_tblChiTiet>().Where(x => x.IdDiem.IdDiem == maBangDiem).ToList();

            if (chiTietBangDiem == null || chiTietBangDiem.Count == 0)
            {
                return Json(new Exception($"Không tìm thấy chi tiết bài làm \"{maBangDiem}\""));
            }

            int diem = 0;

            string strSQL = "";
            foreach (CD_tblChiTiet chiTiet in chiTietBangDiem)
            {//tiến hành kiểm tra đáp án của tất cả các câu hỏi được trả lời
                //if(chiTiet.LuaChon == cauHois.GetType().GetProperty(cauHois.Single(x=>x.IdCauHoi==chiTiet.IdCauHoi.IdCauHoi).DapAn).GetValue(cauHois, null).ToString())
                if (chiTiet.LuaChon == chiTiet.IdCauHoi.GetMemberValue(chiTiet.IdCauHoi.DapAn).ToString())
                {
                    chiTiet.Dung = true;
                    strSQL += $"Update CD_tblChiTiet Set Dung=1 Where IdChiTiet = {chiTiet.IdChiTiet}; ";
                    diem++;
                }
            }
            strSQL += $"Update CD_tblDiem set Diem={diem}, HoanThanh=1, DuDoan={tongSoDuDoan}, ThoiGianKetThuc='{DateTime.Now}' Where IdDiem={maBangDiem}; ";
            unit.ExecuteNonQuery(strSQL);
            strSQL = "SELECT Format(DATEADD(second, DATEDIFF(second, ThoiGianBatDau, ThoiGianKetThuc), '00:00:00'),'mm:ss') AS ThoiGianLamBai FROM CD_tblDiem";
            strSQL += $" WHERE IdDiem ={maBangDiem}";
            string s = unit.ExecuteQuery(strSQL).ResultSet[0].Rows[0].Values[0].ToString();
            return Json(new { diem = diem, thoigian = (s) }, JsonRequestBehavior.AllowGet);
        }
        public async Task<JsonResult> capNhatDuLieuBaiLam(int maBangDiem, List<CD_tblChiTietViewModel> chiTietBangDiems)
        {
            string strSQL = "";
            foreach (CD_tblChiTietViewModel chiTiet in chiTietBangDiems)
            {
                if (chiTiet.IdChiTiet > 0)
                    strSQL += $"UPDATE CD_tblChiTiet SET LuaChon=N'{chiTiet.LuaChon}' WHERE IdChiTiet = {chiTiet.IdChiTiet}; ";
            }
            try
            {
                await unit.ExecuteNonQueryAsync(strSQL);

                return Json(true, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new Exception(ex.Message), JsonRequestBehavior.AllowGet);
            }
        }
        [Route("CD_BaiLam_ThongBao")]
        public ActionResult ThongBaoDaLamBai(string diemThi)
        {
            CD_tblTaiKhoanViewModel taikhoan = TempData["taiKhoan"] as CD_tblTaiKhoanViewModel;
            //Kiểm tra thông tin bài làm
            if (taikhoan == null || taikhoan.IdTaiKhoan == 0) return RedirectToAction("DangNhap", "CD_TaiKhoan");
            return View(TempData["diemThi"]);
        }
        public class ThongTinBaiLam
        {
            public List<int> IdChiTiet { get; set; }
            public int IdDiem { get; set; }
            public int ThoiGianLamBai { get; set; }
            public int TongSoCauHoi { get; set; }
            public string HoTen { get; set; }
            public string DonVi { get; set; }
            public List<CD_tblCauHoiViewModel> lstCauHoi { get; set; }
            public List<CD_tblChiTietViewModel> lstChiTiet { get; set; }
        }
    }
}