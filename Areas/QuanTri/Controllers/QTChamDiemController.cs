using DevExpress.Spreadsheet;
using DevExpress.Web.Mvc;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("totruong", "gv")]
    public class QTChamDiemController : Controller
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
        // GET: QuanTri/QTChamDiem
        public ActionResult Index()
        {
            return View();
        }
        /// <summary>
        /// Lấy thông tin bài làm theo lớp và kỳ kiểm tra
        /// </summary>
        /// <param name="maKyKT"></param>
        /// <param name="tenLop"></param>
        /// <param name="tenTaiKhoan"></param>
        /// <returns></returns>
        [HttpGet]
        public ActionResult GetBaiLam(string maKyKT, string tenLop, string tenTaiKhoan)
        {
            if (maKyKT == null && tenLop == null) return PartialView();
            if (maKyKT == "")
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.BadRequest;
                return Content("Kỳ kiểm tra vẫn chưa được chọn!");
            }
            if (tenLop == "")
            {
                Response.StatusCode = (Int32)System.Net.HttpStatusCode.BadRequest;
                return Content("Lớp vẫn chưa được chọn!");
            }
            string strSQL = $"GetBaiLamByLop_MaKyKT_pro '{tenLop}', '{maKyKT}'";
            if (maKyKT != null && tenLop == "")
                strSQL = $"GetBaiLamByGV_MaKyKT_pro '{tenTaiKhoan}','{maKyKT}'";
            SelectedData data = new SelectedData();
            data = unit.ExecuteQueryWithMetadata(strSQL);
            List<BaiLamTuLuanModel> bangdiem = data.CastTo<BaiLamTuLuanModel>();
            return PartialView(bangdiem);
        }
        [HttpPost]
        public ActionResult GetChiTietBaiLam(string chiTietId)
        {
            if (chiTietId == null) return PartialView();
            string strSQL = "Select ch.NoiDung, ch.NoiDungPicPath, DiemChiTiet, bd.Diem, ch.DapAn as fileType, ct.Id as ChiTietId, HoTen, hs.Lop, DapAnHocSinhChon, NhanXetCuaGV " +
                            "From tblChiTietBangDiem ct, tblBangDiem bd, tblHocSinh hs, tblCauHoi ch " +
                            $"Where ch.Id = ct.MaCauHoi and hs.Id=bd.HocSinh and ct.MaBangDiem = bd.MaBangDiem and ct.Id={chiTietId}";
            var data = unit.ExecuteQueryWithMetadata(strSQL);
            if (data == null) return PartialView();
            if (data.ResultSet[1].Rows.Length == 0)
            {
                Response.StatusCode = (int)HttpStatusCode.BadRequest;
                return Content("Chi tiết bài làm hiện đã không còn tồn tại!");
            }
            List<BaiLamTuLuanModel> bangdiem = data.CastTo<BaiLamTuLuanModel>();
            BaiLamTuLuanModel result = bangdiem.First();

            result.DaChamDiem = result.DapAnHocSinhChon.Contains("daChamDiem");

            strSQL = $"Select count(*) From tblChiTietBangDiem Where mabangdiem in (select mabangdiem from tblchitietbangdiem where Id={chiTietId}) and quiztype=5";
            int sdata = unit.ExecuteScalar(strSQL).ToInt16();
            result.MaxPoint = 3.0d / sdata;
            
            return PartialView(result);
        }
        public ActionResult partialContentFile(string noiDung, FileType fileType, string chiTietId)
        {
            string strSQL = $"select DaHoanThanh as Text, HoTen as Value from tblbangdiem bd, tblHocSinh hs where bd.hocsinh=hs.id and mabangdiem = (select mabangdiem from tblchitietbangdiem where id=${chiTietId})";
            SelectedData r = unit.ExecuteQueryWithMetadata(strSQL);
            List<TextValueViewModel> textValue = r.CastTo<TextValueViewModel>();
            if (noiDung == "@@Chưa trả lời") return Content("<span class=text-center><h1>Không có thông tin bài làm!</h1></span>");
            if (textValue[0].Text == "False") return Content($"<span class=text-center><h1>Bạn {textValue[0].Value} chưa nộp bài!</h1></span>");
            SharePointHelper sharePointHelper = new SharePointHelper();
            ResultFile objNoiDung = JsonConvert.DeserializeObject<ResultFile>(noiDung);
            string result = "";
            TextValueViewModel model = new TextValueViewModel();
            switch (fileType)
            {
                case FileType.Excel:
                    return PartialView("partialExcel", objNoiDung.fileId);
                case FileType.Word:
                case FileType.PowerPoint:
                    Task<string> t = Task.Run(async () =>
                    {
                        return await sharePointHelper.GetEmbedLink(objNoiDung.fileId).ConfigureAwait(true);
                    });

                    result = t.Result;
                    model.Text = result;
                    model.Value = chiTietId;
                    return PartialView("partialPptxDocx", model);
                case FileType.Video:
                    string regexPattern = @"^(?:https?:\/\/(?:www\.)?(?:youtube\.com\/(?:watch\?v=|embed\/|v\/)|youtu\.be\/))([a-zA-Z0-9_-]{11})";
                    // Trích xuất video IDs
                    Match match = Regex.Match(objNoiDung.fileId, regexPattern);
                    result = match.Groups[1].Value;
                    model.Text = result;//Video ID
                    model.Value = chiTietId; //mã chi tiết bài kiểm tra
                    return PartialView("partialVideo", model);
                case FileType.ShortAnswer:
                    return PartialView("partialShortAnswer", objNoiDung.fileId);
                default:
                    return PartialView("partialShortAnswer", objNoiDung.fileId);
            }
        }
        public ActionResult SpreadsheetIframeInstant(string fileId)
        {
            return PartialView("partSpreadsheetIframeInstant", fileId);
        }
        public async Task<ActionResult> OpenFile(string fileId)
        {
            using (Stream data = await new SharePointHelper().GetFileStreamAsync(fileId))
            {
                OfficeFileModel model = new OfficeFileModel();
                model.DocumentId = Guid.NewGuid().ToString();
                model.DocumentFormat = DevExpress.Spreadsheet.DocumentFormat.Xlsx;
                model.DocumentStream = data;
                return SpreadsheetExtension.Open("spreadsheet", model.DocumentId, model.DocumentFormat, () => { return model.DocumentStream; });
            }
        }
        public ActionResult SpreadsheetPartial()
        {
            return PartialView("_SpreadsheetPartial");
        }
        public async Task<JsonResult> RunCode(string code, string inputTest)
        {
            using (var httpClient = new HttpClient())
            {
                var request = new HttpRequestMessage(HttpMethod.Post, "https://api.jdoodle.com/v1/execute");

                var body = new
                {
                    script = code,
                    language = "pascal",
                    versionIndex = "3",
                    stdin = inputTest,
                    clientId = "ca5ecda40b77d9640888e946d3271067",
                    clientSecret = "5b1555a3eb0ca44e748482c92eba45825d96c85089f621ced598eecc1c8c639f",
                };

                var requestBody = JsonConvert.SerializeObject(body);

                request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");

                var response = await httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<JDoodleResponse>(responseJson);
                    string[] output = result.Output.Split('\n');
                    string resutlOutput = "";
                    for (int i = 6; i <= output.Length - 1; i++)
                    {
                        if (output[i].Contains("lines compiled") || output[i].Contains("issued")) continue;
                        resutlOutput += output[i] + '\n';
                    }
                    resutlOutput = resutlOutput.Trim();
                    return Json(resutlOutput, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    // Handle error response from JDoodle API
                }
            }
            return Json(null);
        }
        public async Task<JsonResult> LuuDiemTuLuan(string chiTietId, Single diem, string nhanXetGV,string luaChon)
        {
            string strSQL = $"select DaHoanThanh as Text, HoTen as Value from tblbangdiem bd, tblHocSinh hs where bd.hocsinh=hs.id and mabangdiem = (select mabangdiem from tblchitietbangdiem where id=${chiTietId})";
            SelectedData r = unit.ExecuteQueryWithMetadata(strSQL);
            List<TextValueViewModel> textValue = r.CastTo<TextValueViewModel>();
            if (textValue[0].Text == "False")
            {
                Response.StatusCode = (int)HttpStatusCode.BadRequest;
                return Json($"Bạn {textValue[0].Value} chưa nộp bài!",JsonRequestBehavior.AllowGet);
            }
            strSQL = $"select DapAnHocSinhChon as Text,N'Học sinh' as Value from tblchitietbangdiem where id={chiTietId}";
            r = unit.ExecuteQueryWithMetadata(strSQL);
            textValue = r.CastTo<TextValueViewModel>();
            if (textValue[0].Text == "@@Chưa trả lời")
            {
                Response.StatusCode = (int)HttpStatusCode.BadRequest;
                return Json($"Không có thông tin bài làm!", JsonRequestBehavior.AllowGet);
            }

            if (nhanXetGV == "" || nhanXetGV == null) nhanXetGV = "Không có nhận xét";
            if (chiTietId == null || chiTietId == "0")
            {
                Response.StatusCode =(int) HttpStatusCode.BadRequest;
                return Json($"Không tìm thấy chi tiết bảng điểm!<br/>Mã {chiTietId}",JsonRequestBehavior.AllowGet);
            }
            JObject json = JObject.Parse(luaChon);
            json["daChamDiem"] = "true";
            string updateJson = json.ToString();
            updateJson = updateJson.Replace("\r\n  ", "");

            strSQL = $"Update tblChiTietBangDiem Set DiemChiTiet={diem}, NhanXetCuaGV=N'{nhanXetGV}', DapAnHocSinhChon=N'{updateJson}' Where Id={chiTietId}";
            try
            {
                await unit.ExecuteNonQueryAsync(strSQL);
                
                return Json(diem, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(ex, JsonRequestBehavior.AllowGet);
            }

        }
        public ActionResult TinhDiemTuLuan(string kyKTId, string lop)
        {
            try
            {
                if (kyKTId == null || kyKTId == "" || kyKTId == "0")
                {
                    throw new Exception("Chưa chọn kỳ kiểm tra! Không thể tính điểm");
                }
                if (lop == null || lop == "" || lop == "0")
                {
                    throw new Exception("Chưa có thông tin lớp! Không thể tính điểm");
                }

                //SelectedData sData = SprocHelper.ExecTinhDiemBaiLamTuLuan_byLop_pro(unit, kyKTId, lop);
                List<BaiLamTuLuan> chiTietBangDiem = unit.Query<tblChiTietBangDiem>().Where(x => x.MaKyKT.ToString() == kyKTId && x.MaBangDiem.HocSinh.Lop == lop)
                                        .Select(x => new BaiLamTuLuan
                                        {
                                            MaChiTiet = x.Id,
                                            CauHoi = x.MaCauHoi,
                                            DapAnHocSinhChon = x.DapAnHocSinhChon,
                                            Diem = (double)x.MaCauHoi.Diem,
                                            DapAnDung = x.MaCauHoi.DapAn,
                                            MaBangDiem = x.MaBangDiem.MaBangDiem,
                                        }).ToList();
                //List<int> maCauHois = chiTietBangDiem.Select(x => x.CauHoi.Id).Distinct().ToList();
                //List<CauHoi_DapAn> cauHoi_DapAns = unit.Query<tblCauHoi>().Where(x => maCauHois.Contains(x.Id)).Select(x => new CauHoi_DapAn { MaCauHoi = x.Id, DapAn = x.getTextFromDapAn() }).ToList();
                string strSQL = "";
                List<string> listMaBD=new List<string>();
                listMaBD = chiTietBangDiem.Where(x => x.DapAnHocSinhChon != "@@Chưa trả lời").Select(x => x.MaBangDiem.ToString()).Distinct().ToList();
                //int j = 0;
                #region
                //foreach (var chiTiet in chiTietBangDiem.Select(x=>new { x.MaBangDiem, x.DapAnHocSinhChon }).Distinct())
                //{
                //    if (chiTiet.DapAnHocSinhChon != "@@Chưa trả lời")
                //        listMaBD.Add(chiTiet.MaBangDiem.ToString());
                //    //int soLuongDapAn = chiTiet.DapAnDung.Split('ß').Count();
                //    //double diem = 0.0d, diem1Cau = (float)chiTiet.Diem / soLuongDapAn;
                //    //string[] dapAns = chiTiet.DapAnHocSinhChon.Split('ß');
                //    //string[] dapAnsDung = cauHoi_DapAns.First(x => x.MaCauHoi == chiTiet.CauHoi.Id).DapAn.Split('ß');
                //    //for (int i = 0; i < soLuongDapAn; i++)
                //    //{
                //    //    try
                //    //    {
                //    //        if (dapAns[i] == dapAnsDung[i])
                //    //        {
                //    //            diem += diem1Cau;
                //    //        }
                //    //    }
                //    //    catch (IndexOutOfRangeException ex)
                //    //    {
                //    //        Console.WriteLine(ex.Message);
                //    //        break;
                //    //    }
                //    //}
                //    //chiTiet.Diem = (double)diem;
                //    //strSQL += string.Format("UPDATE tblChiTietBangDiem SET DiemChiTiet={0} WHERE Id={1};", chiTiet.Diem, chiTiet.MaChiTiet);
                //    //if (j == 10)
                //    //{
                //    //    unit.ExecuteNonQuery(strSQL);
                //    //    strSQL = "";
                //    //}
                //}
                //if (strSQL != "")
                //unit.ExecuteNonQuery(strSQL);//Cập nhật dữ liệu điểm cho mỗi câu hỏi
                #endregion
                //Cập nhật dữ liệu bảng điểm chính
                strSQL = "UPDATE tblBangDiem SET Diem=CAST(ISNULL(CT.Score, 0) AS DECIMAL(10,1)) FROM tblBangDiem BD" +
                " JOIN(SELECT MaBangDiem, CAST(SUM(DiemChiTiet) AS DECIMAL(10,1)) AS Score FROM tblChiTietBangDiem  WHERE MaBangDiem in (" + string.Join(",",listMaBD)+")" +
                " GROUP BY MaBangDiem) CT ON bd.MaBangDiem = CT.MaBangDiem";

                unit.ExecuteNonQuery(strSQL);
                return new HttpStatusCodeResult(HttpStatusCode.OK);
            }
            catch (Exception ex)
            {
                Response.StatusCode = (Int32)HttpStatusCode.NotFound;
                return Content(content: ex.Message, contentType: "text/plain", contentEncoding: Encoding.UTF8);
            }
        }
    }
    public class CauHoi_DapAn
    {
        public int MaCauHoi { get; set; }
        public string DapAn { get; set; }
    }
    public class BaiLamTuLuan
    {
        public int MaChiTiet { get; set; }
        public tblCauHoi CauHoi { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public double Diem { get; set; }
        public string DapAnDung { get; set; }
        public int MaBangDiem { get; set; }
    }
    public class BaiLamTuLuanModel
    {

        /// <summary>
        /// Mã học sinh
        /// </summary>
        [Display(Name = "Mã học sinh")]
        public int Id { get; set; }
        [Display(Name = "Mã bảng điểm")]
        public int? MaBangDiem { get; set; }
        [Display(Name = "Lớp")]
        public string Lop { get; set; }
        [Display(Name = "Số thứ tự")]
        public int STTTrongLop { get; set; }
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }
        [Display(Name = "Đã chấm điểm")]
        /// <summary>
        /// Field này dùng để kiểm tra xem bài làm đã được chấm điểm chưa
        /// Nếu đã chấm rồi thì sẽ có thêm 1 giá trị dacham ở trong phần json của DapAnHocSinhChon
        /// </summary>
        public bool? DaChamDiem { get; set; }
        [Display(Name = "Điểm")]
        public double? Diem { get; set; }
        [Display(Name = "Nội dung bài tự luận")]
        public string DapAnHocSinhChon { get; set; }
        [Display(Name = "Nội dung câu hỏi")]
        public string NoiDung { get; set; }
        [Display(Name = "Mã chi tiết bài kiểm tra")]
        public int ChiTietId { get; set; }
        [Display(Name = "Điểm bài tự luận")]
        public double? DiemChiTiet { get; set; }
        public string NhanXetCuaGV { get; set; }
        public string NoiDungPicPath { get; set; }
        public double MaxPoint { get; set; }
        public string fileType { get; set; }
        [DefaultValue(1)]
        public int QuizType { get; set; }
    }
    public class JDoodleResponse
    {
        public string Output { get; set; }
        // Other properties from JDoodle API response can be added here
    }
    public class OfficeFileModel
    {
        public string DocumentId { get; set; }
        public DocumentFormat DocumentFormat { get; set; }
        public byte[] DocumentBytes { get; set; }
        public Stream DocumentStream { get; set; }
    }
}