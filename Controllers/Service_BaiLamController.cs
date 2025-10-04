using DevExpress.Office.Services;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExpress.Xpo.DB.Helpers;
using Hangfire;
using ImageProcessor.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TracNghiemHocSinh.Code;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;

namespace TracNghiemHocSinh.Controllers
{
    /// <summary>
    /// Đây là controller API cho việc xử lý bài làm.
    /// Cập nhật dữ liệu bài làm từ client lên server.
    /// Chấm điểm bài làm từ server về client.
    /// </summary>
    public class Service_BaiLamController : Controller
    {
        #region Init
        private UnitOfWork _uow = new UnitOfWork();
        private EncryptionResult _encryptResult = new EncryptionResult();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _uow.Dispose();
            }
            base.Dispose(disposing);
        }

        // GET: APIBaiLamCRUD
        private (bool,string) getValidHocSinh()
        {
            //Lấy thông tin từ requestPath
            Uri uri = new Uri(HttpContext.Request.UrlReferrer.ToString());
            var query = HttpUtility.ParseQueryString(uri.Query);
            string mahocsinh = "";
            (mahocsinh, _encryptResult) = query.Get("idhs").DecryptWithResult();
            if (_encryptResult==EncryptionResult.Error)
            {
                return (false,null);
            }
            return (true,mahocsinh);
        }
        #endregion

        [AllowAnonymous]
        [HttpGet]
        [ValidateInput(false)]
        public async Task<JsonResult> chamDiem(int maBangDiem, int thoiGianConLai)
        {
            #region //Kiểm tra tính hợp lệ của mã học sinh
            (bool isValid, string mahocsinh) = getValidHocSinh();
            if (!isValid)
            {
                return Json(new { success = false, message = "Invalid" }, JsonRequestBehavior.AllowGet);
            }
            #endregion
            
            #region //0. Khai báo các biến dùng chung
            double diem = 0.0;
            #endregion

            #region //1. Lấy thông tin chi tiết bảng điểm
            List<tblChiTietBangDiem> lstChiTietBangDiem = await _uow.Query<tblChiTietBangDiem>()
                .Where(x => x.MaBangDiem.MaBangDiem == maBangDiem)
                .ToListAsync()
                .ConfigureAwait(false);
            #endregion
            
            #region //2. Tiến hành chấm điểm
            foreach (tblChiTietBangDiem _chiTiet in lstChiTietBangDiem)
            {
                Debug.WriteLine(_chiTiet.DapAnTrongCauHoi_bak);
                //Chấm điểm cho từng câu hỏi
                string dapAn = _chiTiet.MaCauHoi.getTextFromDapAn();
                if (dapAn == _chiTiet.DapAnHocSinhChon)
                {
                    _chiTiet.HoanThanh = true;
                }
                else
                {
                    _chiTiet.HoanThanh = false;
                }
            }
            #endregion
            
            #region //3. Tính điểm
            #endregion
            
            #region //4. Xử lý lưu bảng điểm
            //Lấy thông tin của bảng điểm để tiến hành cập nhật thông tin bảng điểm
            tblBangDiem bangDiem = await _uow.GetObjectByKeyAsync<tblBangDiem>(maBangDiem).ConfigureAwait(true);
            bangDiem.DaHoanThanh = true;
            bangDiem.Diem = diem;
            bangDiem.Save();
            _uow.CommitChanges();
            #endregion
            
            return Json(new {success=true,message="Chấm điểm thành công", diem=diem},JsonRequestBehavior.AllowGet);
        }
        #region Dùng hangfire để lưu bài làm
        /// <summary>
        /// Lưu từng đáp án bài làm của học sinh bằng HangFire
        /// </summary>
        /// <param name="chiTietBangDiemId"></param>
        /// <param name="noiDungTraLoi"></param>
        /// <returns></returns>
        [HttpPost]
        public bool LuuDapAn(string chiTietBangDiemId, string noiDungTraLoi, string maBangDiem, int thoiGianConLai)
        {
            (bool isValid,string mahocsinh)= getValidHocSinh();
            if (!isValid)
            {
                return false;
            }
            BackgroundJob.Enqueue(() =>
                doLiveSave(chiTietBangDiemId, noiDungTraLoi, maBangDiem, thoiGianConLai).ConfigureAwait(false)
            );
            BackgroundJob.Enqueue(() =>
                WriteLog(new Log
                {
                    LogLevel = enumLogLevel.INFO.ToString(),
                    Message = $"Lưu đáp án",
                    Module = "tblChiTietBangDiem",
                    UserName = mahocsinh,
                    ObjectId = chiTietBangDiemId,
                    ExtraData = noiDungTraLoi
                }).ConfigureAwait(false)
            );
            return true;
        }
        [HttpPost]
        public bool CapNhatThoiGianLamBai(string maBangDiem, int thoiGianConLai)
        {
            (bool isValid, string mahocsinh) = getValidHocSinh();
            if (!isValid)
            {
                return false;
            }
            BackgroundJob.Enqueue(() => CapNhatThoiGianLamBaiJob(maBangDiem, thoiGianConLai));

            return true;
        }

        public async Task CapNhatThoiGianLamBaiJob(string maBangDiem, int thoiGianConLai)
        {
            string strSQL = $"Update tblBangDiem set ThoiGianConLai= {thoiGianConLai} where MaBangDiem={maBangDiem};";
            await _uow.ExecuteNonQueryAsync(strSQL).ConfigureAwait(false);
        }
        public async Task doLiveSave(string chiTietBangDiemId, string noiDungTraLoi, string maBangDiem, int thoiGianConLai)
        {
            string strSQL = $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'{noiDungTraLoi.Replace("'", "''")}' where id={chiTietBangDiemId};";
            strSQL += $"Update tblBangDiem set ThoiGianConLai = {thoiGianConLai} Where MaBangDiem={maBangDiem};";
            await _uow.ExecuteNonQueryAsync(strSQL).ConfigureAwait(false);
        }
        public Task WriteLog(Log logEntry)
        {
            string strValues = $"'{logEntry.LogDate}', '{logEntry.LogLevel}', '{logEntry.Message}', '{logEntry.Module}', '{logEntry.UserName}', '{logEntry.ObjectId}', '{logEntry.ExtraData}'";
            //Lưu log vào database
            string strSQL = $"INSERT INTO tblLog (LogDate, LogLevel, Message, Module, UserName, ObjectId, ExtraData) VALUES ({strValues});";
            return _uow.ExecuteNonQueryAsync(strSQL);
        }
        #endregion
    }
}

/// <summary>
/// Đối tượng Log dùng để ghi lại các thông tin log
/// </summary>
public class Log
{
    /// <summary>
    /// Mã định danh của log
    /// </summary>
    public long LogId { get; set; }
    /// <summary>
    /// Ngày giờ ghi log - mặc định là thời điểm hiện tại
    /// </summary>  
    public DateTime LogDate { get; set; } = DateTime.Now;
    /// <summary>
    /// Mức độ log - có thể là INFO, WARN, ERROR
    /// </summary>
    public string LogLevel { get; set; } = enumLogLevel.INFO.ToString();
    /// <summary>
    /// Nội dung log - mô tả hành động hoặc thông tin cần ghi lại
    /// </summary>
    public string Message { get; set; } = "Nội dung ghi Log";
    /// <summary>
    /// Chức năng hoặc module liên quan đến log hoặc tên bảng
    /// </summary>
    public string Module { get; set; } = "Action";
    /// <summary>
    /// Tên người thực hiện hành động
    /// </summary>
    public string UserName { get; set; } = "Tên học sinh";
    /// <summary>
    /// Mã đối tượng liên quan đến log
    /// </summary>
    public string ObjectId { get; set; } = "Mã bảng điểm";
    /// <summary>
    /// Thông tin bổ sung khác liên quan đến log
    /// </summary>
    public string ExtraData { get; set; } = "Dữ liệu Extra";
}
public enum enumLogLevel
{
    INFO,
    WARN,
    ERROR
}