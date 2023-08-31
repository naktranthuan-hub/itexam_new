using DevExpress.Xpo;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http.Results;
using System.Web.Mvc;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("gv","totruong")]
    public class QTCauHoiController : Controller
    {
        // GET: QuanTri/QTDSCauHoi
        private UnitOfWork _uow = new UnitOfWork();
        public ActionResult Index()//Hiển thị danh sách câu hỏi
        {
            return View();
        }
        public ActionResult NhapCauHoi()
        {
            return View();
        }
        public ActionResult XuatDeThi()
        {
            return View();
        }
        [HttpGet]
        [AllowAnonymous]
        public async Task<JsonResult> GetImgSrc(int id)
        {
            try
            {
                var result =await _uow.Query<tblCauHoi>().SingleOrDefaultAsync(x => x.Id == id);
                return Json(result.NoiDungPicPath?? "NoImage.png", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(ex);
            }
        }
        [HttpPost]
        public async Task<HttpStatusCodeResult> CapNhatHinh()
        {
            string fileName = "";
            HttpPostedFileBase file = Request.Files[0];
            if (Request.Browser.Browser.ToUpper() == "IE" || Request.Browser.Browser.ToUpper() == "INTERNETEXPLORER")
            {
                string[] testfiles = file.FileName.Split(new char[] { '\\' });
                fileName = testfiles[testfiles.Length - 1];
            }
            else
            {
                fileName = file.FileName;
            }
            int idCauHoi =int.TryParse(Request.Form["idCauHoi"],out int o)==true?Request.Form["idCauHoi"].ToInt16():-1;
            
            fileName ="Pic_CH_" + idCauHoi +fileName.Remove(0,fileName.LastIndexOf('.')) ;
            tblCauHoi cauHoi =await _uow.GetObjectByKeyAsync<tblCauHoi>(idCauHoi);
            if (cauHoi != null)
            {
                cauHoi.NoiDungPicPath = fileName;
                await _uow.SaveAsync(cauHoi);
                await _uow.CommitChangesAsync();
            }
            else
            {
                return new HttpStatusCodeResult(500, idCauHoi.ToString());
            }

            string directory = Server.MapPath(Setting.GetImagePath);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
            string fileSavePath= System.IO.Path.Combine(directory,fileName);

            try { 
                file.SaveAs(fileSavePath);
               // UploadFileByFTP.DoUpload()
            }
            catch(Exception ex) { return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest, "Tập tin không được tải lên!" + ex.Message); }
            
            return new HttpStatusCodeResult(200, "Hình ảnh đã được cập nhật!"); ;
        }
        private void PopulateViewModel(APIQTCauHoiViewModelForChiTiet viewModel, APIQTCauHoiViewModelForChiTiet values)
        {
            foreach(var field in values.GetType().GetProperties())
            {
                if (field.PropertyType == typeof(string))
                    viewModel.GetType().GetProperty(field.Name).SetValue(viewModel, Convert.ToString(field.GetValue(values)));
                else if (field.PropertyType == typeof(int))
                    viewModel.GetType().GetProperty(field.Name).SetValue(viewModel, Convert.ToInt32(field.GetValue(values)));
                else if (field.PropertyType == typeof(byte[]))
                {
                    if (field.GetValue(values) != null)
                        viewModel.GetType().GetProperty(field.Name).SetValue(viewModel, field.GetValue(values));
                }
                else if (field.Name == "MaKyKTs")
                    viewModel.GetType().GetProperty(field.Name).SetValue(viewModel, field.GetValue(values));
                else if (field.Name == "DapAn")
                {
                    viewModel.GetType().GetProperty(field.Name).SetValue(viewModel, field.GetValue(values));
                }
            }    
        }
        private async Task CopyToModelAsync(APIQTCauHoiViewModelForChiTiet viewModel, tblCauHoi model)
        {
            //Điều chỉnh code ở đâu nhớ điều chỉnh bên APIQTCauHoiController
            model.Id = viewModel.Id;
            model.NoiDung = viewModel.NoiDung;
            model.TraLoi1 = viewModel.TraLoi1;
            model.TraLoi2 = viewModel.TraLoi2;
            model.TraLoi3 = viewModel.TraLoi3;
            model.TraLoi4 = viewModel.TraLoi4;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(viewModel.MaTruong);
            model.DapAn = viewModel.DapAn.ToString("╥");
            model.Lop = viewModel.Lop;
            //Xử lý chỗ này để thêm vào và bớt ra mã kỳ kt trong bộ câu hỏi
            //Câu lệnh lấy toàn bộ thông tin của bộ câu hỏi liên quan đến Mã câu hỏi
            List<tblBoCauHoi> dsMaCauHoi_BoCauHoi = _uow.Query<tblBoCauHoi>().Where(x => x.MaCauHoi.Id == viewModel.Id).Select(x => x).ToList();
            List<int> KyKTCus = new List<int>();
            KyKTCus = dsMaCauHoi_BoCauHoi.Select(x => x.MaKyKT.MaKyKT).ToList();

            if (viewModel.MaKyKTs != null)
            {
                string sqlDelete = $"Delete tblBoCauHoi where MaCauHoi={viewModel.Id} and MaKyKT in (";
                string sqlInsert = "Insert tblBoCauHoi(MaCauHoi,MaKyKT) values(";

                bool cx = false;//cờ kiểm tra có xóa
                bool ct = false;//cờ kiểm tra có thêm
                //1. Lấy toàn bộ thông tin của mã câu hỏi có trong bảng BoCauHoi
                //Lúc đó sẽ có toàn bộ danh sách CauHoi.Id và KyKT.Id
                //2. nếu KyKT.Id không có trong MaKyKTs thì là người dùng vừa bỏ ra - chạy câu lệnh xóa
                //nếu KyKT.Id có trong MaKyKTs thì có sẵn - không cần làm gì với nó
                //nếu MaKyKT không có trong KyKT.Id thì có nghĩa là người dùng vừa thêm vào - chạy câu lệnh thêm

                
                foreach (int k in KyKTCus)
                {
                    if (!viewModel.MaKyKTs.Contains(k))
                    {
                        cx = true;
                        sqlDelete += k.ToString() + ", ";
                    }
                }
                sqlDelete = sqlDelete.Substring(0, sqlDelete.Length - 2) + ");";
                //Tạo câu lệnh thêm bộ câu hỏi mới
                List<int> KyKTMois = new List<int>();
                KyKTMois = viewModel.MaKyKTs.Except(KyKTCus).ToList();
                foreach (int k in KyKTMois)
                {
                    ct = true;
                    sqlInsert += viewModel.Id + ", " + k + "), (";//Dấu , đầu là phân cách từng Field; dấu , sau để kết thúc dòng lệnh
                }
                sqlInsert = sqlInsert.Substring(0, sqlInsert.Length - 4) + ");";
                if (cx) await _uow.ExecuteScalarAsync(sqlDelete);
                if (ct) await _uow.ExecuteScalarAsync(sqlInsert);
            }
            else if(viewModel.MaKyKTs == null && KyKTCus != null)
            {
                await _uow.ExecuteScalarAsync($"Delete tblBoCauHoi where MaCauHoi={viewModel.Id}");
            }    
        }
    }
    #region old code
    //public ActionResult initPopup()
    //{
    //    return PartialView();
    //}
    //public ActionResult TaoMoiCauHoi(string matruong)
    //{
    //    return PartialView(matruong);
    //}
    //public ActionResult GetContentPopupDataGrid()
    //{
    //    return PartialView();
    //}
    //[HttpGet]
    //public ActionResult ChiTietCauHoi(string matruong, int id)
    //{
    //    tblCauHoi cauHoi = _uow.Query<tblCauHoi>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower() && x.Id == id).FirstOrDefault();
    //    APIQTCauHoiViewModelForChiTiet tblcauhois =  new APIQTCauHoiViewModelForChiTiet
    //        {
    //            Id =      cauHoi.Id,
    //            NoiDung = cauHoi.NoiDung,
    //            TraLoi1 = cauHoi.TraLoi1,
    //            TraLoi2 = cauHoi.TraLoi2,
    //            TraLoi3 = cauHoi.TraLoi3,
    //            TraLoi4 = cauHoi.TraLoi4,
    //            TraLoi5 = cauHoi.TraLoi5,
    //            TraLoi6 = cauHoi.TraLoi6,
    //            TraLoi7 = cauHoi.TraLoi7,
    //            TraLoi8 = cauHoi.TraLoi8,
    //            NoiDungPicPath = Setting.GetImagePath+ cauHoi.NoiDungPicPath,
    //            MaTruong = cauHoi.MaTruong.MaTruong,
    //            Lop = cauHoi.Lop,
    //            QuizType=(QuizType)cauHoi.quizType,
    //            MaKyKTs = cauHoi.tblBoCauHois.Select(x => x.MaKyKT.MaKyKT).ToArray(),
    //        };
    //    tblcauhois.DapAn = cauHoi.DapAn.Split('╥').ToArray();
    //    return PartialView(tblcauhois);
    //}

    //public ActionResult CapNhatCauHoi(string matruong, int id)
    //{
    //    return PartialView();
    //}
    //[HttpPost]
    //public async Task<JsonResult> CapNhatCauHoi(string matruong, int id, APIQTCauHoiViewModelForChiTiet formCollection)
    //{
    //    var cauhoi = await _uow.GetObjectByKeyAsync<tblCauHoi>(id);
    //    var viewModel = new APIQTCauHoiViewModelForChiTiet();
    //    if (cauhoi == null) { return Json($"Không tìm thấy câu hỏi {id}"); }

    //    if (ModelState.IsValid)
    //    {
    //        //Xử lý dữ liệu đàu vào
    //        PopulateViewModel(viewModel, formCollection);
    //        await CopyToModelAsync(viewModel, cauhoi);
    //        await _uow.CommitTransactionAsync();

    //        return Json(true);
    //    }
    //    return Json("Cập nhật dữ liệu bị lỗi!");
    //}
    #endregion
}