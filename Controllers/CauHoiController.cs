using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh
{
    public enum QuizType
    {
        MotLuaChon = 1,
        NhieuLuaChon = 2,
        GhepNoi = 3,
        SapXep = 4,
        TuLuan = 5,
        DragWord = 6,
        TrueFalse = 7
    }
    public enum KeyCode
    {
        Trai = 37,
        Phai = 39,
        Tren = 38,
        Duoi = 40,
        Tab = 9,
        Enter = 13
    }
}
namespace TracNghiemHocSinh.Controllers
{
    // If you need to use Data Annotation attributes, attach them to this view model instead of an XPO data model.
    public class DSCauHoi
    {
        public DSCauHoi()
        {
            data = new List<CauHoiViewModel>();
        }
        /// <summary>
        /// Dữ liệu được DeserializeObject từ JSon của API
        /// </summary>
        public List<CauHoiViewModel> data { get; set; }
        public int RowCount { get { return data.Count; } }
    }

    public class CauHoiViewModel
    {
        /// <summary>
        /// Mã câu hỏi
        /// </summary>
        public int Id { get; set; }
        public string NoiDung { get; set; }
        public string TraLoi1 { get; set; }
        public string TraLoi2 { get; set; }
        public string TraLoi3 { get; set; }
        public string TraLoi4 { get; set; }
        public string TraLoi5 { get; set; }
        public string TraLoi6 { get; set; }
        public string TraLoi7 { get; set; }
        public string TraLoi8 { get; set; }
        public string NoiDungPic { get; set; }
        public string TraLoi1Pic { get; set; }
        public string TraLoi2Pic { get; set; }
        public string TraLoi3Pic { get; set; }
        public string TraLoi4Pic { get; set; }
        public string NoiDungPicPath { get; set; }
        public string TraLoi1PicPath { get; set; }
        public string TraLoi2PicPath { get; set; }
        public string TraLoi3PicPath { get; set; }
        public string TraLoi4PicPath { get; set; }
        public string MaTruong { get; set; }
        public string DapAn { get; set; }
        public string Lop { get; set; }
        public int STT { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public int quizType { get; set; }
        /// <summary>
        /// Lưu trữ lúc gán câu hỏi vào chi tiết bảng nhầm lưu trữ lại để xử lý nhanh lúc dùng hàm Save1Cau trong LamBaiController
        /// </summary>
        public int chiTietBangDiemId { get; set; }
    }

    public enum model : int
    {
        STT = 0,
        Id = 1,
        NoiDung = 2,
        TraLoi1 = 3,
        TraLoi2 = 4,
        TraLoi3 = 5,
        TraLoi4 = 6,
        TraLoi5 = 7,
        TraLoi6 = 8,
        TraLoi7 = 9,
        TraLoi8 = 10,
        MaTruong = 11,
        DapAn = 12,
        Lop = 13,
        quizType = 14,
        NoiDungPicPath = 15,
        TraLoi1PicPath = 16,
        TraLoi2PicPath = 17,
        TraLoi3PicPath = 18,
        TraLoi4PicPath = 19,
    }
    [Route("api/CauHoi/{action}", Name = "CauHoiApi")]
    public class CauHoiController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public HttpResponseMessage GetForLamBaiv2(tblKyKT kyKT, DataSourceLoadOptions loadOptions)
        {
            try
            {
                IEnumerable<CauHoiViewModel> tblcauhois;
                if (kyKT.LuaChonPhanLoaiCauHoi == "1:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0,9:0,10:0") throw new Exception("Chưa phân loại câu hỏi");
                if (kyKT == null) return Request.CreateErrorResponse(HttpStatusCode.NoContent,"Lấy thông tin câu hỏi! Kỳ kiểm tra bị rỗng!");
                SelectedData sproc = new SelectedData();
                sproc = _uow.ExecuteQueryWithMetadata($"EXEC GetCauHoiByKyKT2 {kyKT.MaKyKT}, {kyKT.KhoiLop}");
                int tongSoCauHoiCanLay = kyKT.TongSoCauHoi;

                tblcauhois = XuLyDuLieuCauHoi(sproc);
                if(tblcauhois.Count() == 0) return Request.CreateErrorResponse(HttpStatusCode.NoContent, "Lấy thông tin câu hỏi! Không có câu hỏi nào trong kỳ kiểm tra này!");
                foreach (CauHoiViewModel cauHoi in tblcauhois.Where(x => x.quizType == (int)QuizType.DragWord))
                {
                    //Xử lý nội dung câu hỏi của câu hỏi điền khuyết
                    if (cauHoi.quizType == (int)QuizType.DragWord)
                    {
                        cauHoi.NoiDung = cauHoi.NoiDung.Replace("<span class=\"dx-variable\" data-var-start-esc-char=\"\" data-var-end-esc-char=\"\" data-var-value=\"{blank}\">﻿<span contenteditable=\"false\">{blank}</span>﻿</span>", "{blank}");
                    }
                }
                loadOptions.Take = tongSoCauHoiCanLay;
                return Request.CreateResponse(DataSourceLoader.Load(tblcauhois, loadOptions));
            }
            catch (Exception e)
            {
                return Request.CreateErrorResponse(HttpStatusCode.NoContent, e.Message);
            }
        }
        [HttpGet]
        public HttpResponseMessage GetForLamBaiv3(tblKyKT kyKT,DataSourceLoadOptions loadOptions)
        {
            return GetForLamBaiv2(kyKT, loadOptions);
        }

        [HttpGet]
        public HttpResponseMessage Get(int makykt, string lop, DataSourceLoadOptions loadOptions)
        {
            try
            {
                var kykt = _uow.Query<tblKyKT>().Where(x => x.MaKyKT == makykt).SingleOrDefault();
                if (kykt.LuaChonPhanLoaiCauHoi == "1:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0,9:0,10:0") throw new Exception("Chưa phân loại câu hỏi");
                //string lop = "7";
                //if (HttpContext.Current.Session != null && HttpContext.Current.Session["User"] != null) lop = (HttpContext.Current.Session["User"] as ApplicationUser).Lop.Substring(0, 1);
                if (kykt == null) return null;
                //var sproc2 = SprocHelper.ExecGetCauHoiByKyKT(_uow, makykt);
                SelectedData sproc = new SelectedData();
                if (kykt.MaTruong.MaTruong.ToLower() == "pgd")
                    sproc = _uow.ExecuteQueryWithMetadata($"EXEC GetCauHoiHuyenByKyKT {makykt},{lop}");
                else
                    sproc = _uow.ExecuteQueryWithMetadata($"EXEC GetCauHoiByKyKT2 {makykt}, {lop}");

                bool trontl = kykt.TronTL;

                int tongSoCauHoiCanLay = kykt.TongSoCauHoi;
                //Gửi tổng số câu hỏi cần lấy lên ViewBag để dùng cho tạo STTCauHoi

                IEnumerable<CauHoiViewModel> tblcauhois;
                tblcauhois = XuLyDuLieuCauHoi(sproc);
                if (trontl)
                {
                    List<CauHoiViewModel> cauhois = new List<CauHoiViewModel>();
                    Random rnd = new Random();
                    foreach (CauHoiViewModel cauHoi in tblcauhois)
                    {
                        //Biến dùng để thay đổi vị trí câu trả lời
                        //Không cần quan tâm tới câu trả lời thay đổi thì không kiểm tra được đúng sai
                        //vì khi kiểm tra đúng sai là sẽ kiểm tra trên DB

                        //Lấy random câu trả lời
                        List<string> tl = new List<string>();

                        if (cauHoi.quizType == (int)QuizType.GhepNoi)
                        {
                            tl = new List<string> { cauHoi.TraLoi5, cauHoi.TraLoi6, cauHoi.TraLoi7, cauHoi.TraLoi8 };
                        }
                        else if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                        {
                            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi2, cauHoi.TraLoi3, cauHoi.TraLoi4 };
                        }
                        else if (cauHoi.quizType == (int)QuizType.NhieuLuaChon || cauHoi.quizType == (int)QuizType.SapXep || cauHoi.quizType == (int)QuizType.DragWord)
                        {
                            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi3, cauHoi.TraLoi2, cauHoi.TraLoi4 };
                            if (cauHoi.TraLoi5 != null) tl.Add(cauHoi.TraLoi5);
                            if (cauHoi.TraLoi6 != null) tl.Add(cauHoi.TraLoi6);
                            if (cauHoi.TraLoi7 != null) tl.Add(cauHoi.TraLoi7);
                            if (cauHoi.TraLoi8 != null) tl.Add(cauHoi.TraLoi8); //Đang bị lỗi khu vực này
                        }
                        List<string> tlSauKhiDoi = new List<string>();
                        List<string> tlPic = new List<string> { cauHoi.TraLoi1PicPath, cauHoi.TraLoi3PicPath, cauHoi.TraLoi2PicPath, cauHoi.TraLoi4PicPath };
                        List<string> tlPicSauKhiDoi = new List<string>();
                        while (tl.Count > 0)
                        {
                            int index = rnd.Next(0, tl.Count);
                            tlSauKhiDoi.Add(tl[index]);
                            tl.RemoveAt(index);
                            if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                            {
                                tlPicSauKhiDoi.Add(tlPic[index]);
                                tlPic.RemoveAt(index);
                            }
                        }
                        //Gán lại câu trả lời

                        if (cauHoi.quizType == (int)QuizType.NhieuLuaChon || cauHoi.quizType == (int)QuizType.SapXep || cauHoi.quizType == (int)QuizType.DragWord)
                        {
                            cauHoi.TraLoi1 = tlSauKhiDoi[0];
                            cauHoi.TraLoi2 = tlSauKhiDoi[1];
                            cauHoi.TraLoi3 = tlSauKhiDoi[2];
                            cauHoi.TraLoi4 = tlSauKhiDoi[3];
                            if (cauHoi.TraLoi5 != null) cauHoi.TraLoi5 = tlSauKhiDoi[4];
                            if (cauHoi.TraLoi6 != null) cauHoi.TraLoi6 = tlSauKhiDoi[5];
                            if (cauHoi.TraLoi7 != null) cauHoi.TraLoi7 = tlSauKhiDoi[6];
                            if (cauHoi.TraLoi8 != null) cauHoi.TraLoi8 = tlSauKhiDoi[7];
                        }
                        else if (cauHoi.quizType == (int)QuizType.GhepNoi)
                        {
                            cauHoi.TraLoi1 = cauHoi.TraLoi1;
                            cauHoi.TraLoi2 = cauHoi.TraLoi2;
                            cauHoi.TraLoi3 = cauHoi.TraLoi3;
                            cauHoi.TraLoi4 = cauHoi.TraLoi4;
                            cauHoi.TraLoi5 = tlSauKhiDoi[0];
                            cauHoi.TraLoi6 = tlSauKhiDoi[1];
                            cauHoi.TraLoi7 = tlSauKhiDoi[2];
                            cauHoi.TraLoi8 = tlSauKhiDoi[3];
                        }
                        if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                        {
                            cauHoi.TraLoi1 = tlSauKhiDoi[0];
                            cauHoi.TraLoi2 = tlSauKhiDoi[1];
                            cauHoi.TraLoi3 = tlSauKhiDoi[2];
                            cauHoi.TraLoi4 = tlSauKhiDoi[3];
                            cauHoi.TraLoi1PicPath = tlPicSauKhiDoi[0];
                            cauHoi.TraLoi2PicPath = tlPicSauKhiDoi[1];
                            cauHoi.TraLoi3PicPath = tlPicSauKhiDoi[2];
                            cauHoi.TraLoi4PicPath = tlPicSauKhiDoi[3];
                        }
                        else
                        {
                            cauHoi.TraLoi1PicPath = cauHoi.TraLoi2PicPath = cauHoi.TraLoi3PicPath = cauHoi.TraLoi4PicPath = null;
                        }
                        cauhois.Add(cauHoi);
                    }
                    tblcauhois = cauhois.AsEnumerable();
                }
                foreach (CauHoiViewModel cauHoi in tblcauhois.Where(x => x.quizType == (int)QuizType.DragWord))
                {
                    //Xử lý nội dung câu hỏi của câu hỏi điền khuyết
                    if (cauHoi.quizType == (int)QuizType.DragWord)
                    {
                        cauHoi.NoiDung = cauHoi.NoiDung.Replace("<span class=\"dx-variable\" data-var-start-esc-char=\"\" data-var-end-esc-char=\"\" data-var-value=\"{blank}\">﻿<span contenteditable=\"false\">{blank}</span>﻿</span>", "{blank}");
                    }
                }
                loadOptions.Take = tongSoCauHoiCanLay;
                return Request.CreateResponse(DataSourceLoader.Load(tblcauhois, loadOptions));
            }
            catch (Exception e)
            {
                return Request.CreateErrorResponse(HttpStatusCode.NoContent, e.Message);
            }
        }

        /// <summary>
        /// Lấy câu hỏi từ Procedure trả về kết quả là 1 IEnumerable<CauHoiViewModel>
        /// </summary>
        /// <param name="makykt"></param>
        /// <param name="loadOptions"></param>
        /// <returns></returns>
        [HttpGet]
        public HttpResponseMessage Getv2(int makykt, DataSourceLoadOptions loadOptions)
        {
            var kykt = _uow.Query<tblKyKT>().Where(x => x.MaKyKT == makykt).SingleOrDefault();
            string lop = "6";
            if (HttpContext.Current.Session != null && HttpContext.Current.Session["User"] != null) lop = (HttpContext.Current.Session["User"] as ApplicationUser).Lop.Substring(0, 1);
            if (kykt == null) return null;
            //var sproc2 = SprocHelper.ExecGetCauHoiByKyKT(_uow, makykt);
            SelectedData sproc = new SelectedData();
            if (kykt.MaTruong.MaTruong.ToLower() == "pgd")
                sproc = _uow.ExecuteQueryWithMetadata($"EXEC GetCauHoiHuyenByKyKT {makykt},{lop}");
            else
                sproc = _uow.ExecuteQueryWithMetadata($"EXEC GetCauHoiByKyKT2 {makykt},{lop}");

            //bool trontl = kykt.TronTL;

            int tongSoCauHoiCanLay = kykt.TongSoCauHoi;
            //Gửi tổng số câu hỏi cần lấy lên ViewBag để dùng cho tạo STTCauHoi

            IEnumerable<CauHoiViewModel> tblcauhois;
            tblcauhois = XuLyDuLieuCauHoi(sproc);

            loadOptions.Take = tongSoCauHoiCanLay;
            return Request.CreateResponse(DataSourceLoader.Load(tblcauhois, loadOptions));
        }

        /// <summary>
        /// Tiến hành xử lý dữ liệu từ bảng câu hỏi trả về kết quá là 1 IEnumerable<CauHoiViewModel>
        /// </summary>
        /// <param name="selectedData">Dữ liệu có từ ouw lấy trên DB</param>
        /// <returns></returns>
        private IEnumerable<CauHoiViewModel> XuLyDuLieuCauHoi(SelectedData selectedData)
        {
            var _index = selectedData.ResultSet[0].Rows.ToDictionary(row => row.Values[0].ToString(), row => selectedData.ResultSet[0].Rows.ToList().FindIndex(r => r == row));
            var data = from db in selectedData.ResultSet[1].Rows
                       select new CauHoiViewModel
                       {
                           STT = db.Values[_index["STT"]].ToInt16(),
                           Id = Convert.ToInt32(db.Values[_index["Id"]]),
                           NoiDung = db.Values[_index["NoiDung"]].ToString(),
                           TraLoi1 = db.Values[_index["TraLoi1"]].ToString(),
                           TraLoi2 = db.Values[_index["TraLoi2"]].ToString(),
                           TraLoi3 = db.Values[_index["TraLoi3"]].ToString(),
                           TraLoi4 = db.Values[_index["TraLoi4"]].ToString(),
                           TraLoi5 = (string)db.Values[_index["TraLoi5"]],
                           TraLoi6 = (string)db.Values[_index["TraLoi6"]],
                           TraLoi7 = (string)db.Values[_index["TraLoi7"]],
                           TraLoi8 = (string)db.Values[_index["TraLoi8"]],
                           NoiDungPicPath = (string)db.Values[_index["NoiDungPicPath"]] == null ? null : Setting.GetImagePath + (string)db.Values[_index["NoiDungPicPath"]],
                           TraLoi1PicPath = (string)db.Values[_index["TraLoi1PicPath"]] == null ? null : Setting.GetImagePath + (string)db.Values[_index["TraLoi1PicPath"]],
                           TraLoi2PicPath = (string)db.Values[_index["TraLoi2PicPath"]] == null ? null : Setting.GetImagePath + (string)db.Values[_index["TraLoi2PicPath"]],
                           TraLoi3PicPath = (string)db.Values[_index["TraLoi3PicPath"]] == null ? null : Setting.GetImagePath + (string)db.Values[_index["TraLoi3PicPath"]],
                           TraLoi4PicPath = (string)db.Values[_index["TraLoi4PicPath"]] == null ? null : Setting.GetImagePath + (string)db.Values[_index["TraLoi4PicPath"]],
                           DapAn = (db.Values[_index["DapAn"]].ToString() + "♀" + NewMethod.RandomString()).Encrypt(),
                           Lop = db.Values[_index["Lop"]].ToString(),
                           MaTruong = db.Values[_index["MaTruong"]].ToString(),
                           quizType = (db.Values[_index["quizType"]]).ToInt16(),
                           DapAnHocSinhChon = "@@Chưa trả lời"
                       };
            return data;
        }

        [HttpGet]
        public async Task<HttpResponseMessage> tblDSTruongTHCSLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblDSTruongTHCS>()
                         orderby i.TenTruong
                         select new
                         {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _uow.Dispose();
            }
            base.Dispose(disposing);
        }
    }

}
