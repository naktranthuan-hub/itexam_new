using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using TracNghiemHocSinh.dbTracNghiem;
using System.Net;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("totruong","gv")]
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
            if(chiTietId == null) return PartialView();
            string strSQL = "Select ch.NoiDung, ct.Id as ChiTietId,HoTen,hs.Lop, DapAnHocSinhChon, NhanXetCuaGV "+
                            "From tblChiTietBangDiem ct, tblBangDiem bd, tblHocSinh hs, tblCauHoi ch "+
                            $"Where ch.Id = ct.MaCauHoi and hs.Id=bd.HocSinh and ct.MaBangDiem = bd.MaBangDiem and ct.Id={chiTietId}";
            var data = unit.ExecuteQueryWithMetadata(strSQL);
            if (data == null) return PartialView();
            
            List<BaiLamTuLuanModel> bangdiem = data.CastTo<BaiLamTuLuanModel>();
            return PartialView(bangdiem);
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
                    clientId= "ca5ecda40b77d9640888e946d3271067",
                    clientSecret= "5b1555a3eb0ca44e748482c92eba45825d96c85089f621ced598eecc1c8c639f",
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
                    for(int i= 6; i <= output.Length-1; i++)
                    {
                        if (output[i].Contains("lines compiled") || output[i].Contains("issued")) continue;
                        resutlOutput += output[i]+'\n';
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
        public async Task<JsonResult> LuuDiemTuLuan(string chiTietId,Single diem, string nhanXetGV)
        {
            if (nhanXetGV == ""|| nhanXetGV==null) nhanXetGV = "Không có nhận xét";
            if(chiTietId == null || chiTietId=="0") throw new ArgumentNullException(nameof(chiTietId));
            string strSQL = $"Update tblChiTietBangDiem Set DiemChiTiet={diem}, NhanXetCuaGV=N'{nhanXetGV}' Where Id={chiTietId}";
            try
            {
                await unit.ExecuteNonQueryAsync(strSQL);
                return Json(diem, JsonRequestBehavior.AllowGet);
            }
            catch(Exception ex)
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

                SelectedData sData = SprocHelper.ExecTinhDiemBaiLamTuLuan_byLop_pro(unit, kyKTId, lop);
                return new HttpStatusCodeResult(HttpStatusCode.OK);
            }
            catch (Exception ex)
            {
                Response.StatusCode =(Int32) HttpStatusCode.NotFound;
               return  Content(content:ex.Message,contentType: "text/plain",contentEncoding: Encoding.UTF8);
            }
        }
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
        [Display(Name = "Điểm")]
        public double? Diem { get; set; }
        [Display(Name = "Nội dung bài tự luận")]
        public string DapAnHocSinhChon { get; set; }
        [Display(Name = "Nội dung câu hỏi")]
        public string NoiDung { get; set; }
        [Display(Name = "Mã chi tiết bài kiểm tra")]
        public int ChiTietId { get; set; }
        [Display(Name = "Điểm chi tiết")]
        public double? DiemChiTiet { get; set; }
        public string NhanXetCuaGV { get; set; }
    }
    public class JDoodleResponse
    {
        public string Output { get; set; }
        // Other properties from JDoodle API response can be added here
    }
}