using DevExpress.Data.Filtering;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using Microsoft.Ajax.Utilities;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;

namespace TracNghiemHocSinh.Controllers
{
    
    [CustomAuth("gv", "totruong","hs")]
    public class QRController : Controller
    {
        public ActionResult Index()
        {
            return View();
        }
        // GET: QR
        //[CustomAuth("gv", "totruong","hs")]
        public ActionResult MakeNew()
        {
            return View();
        }

        //[CustomAuth("gv", "totruong","hs")]
        public ActionResult Manage()
        {
            return View();
        }

        /// <summary>
        /// Lấy tên tài khoản từ cookie GiaoVien hoặc HocSinh
        /// </summary>
        private string GetTenTaiKhoan()
        {
            HttpCookie gvCookie = HttpContext.Request.Cookies["GiaoVien"];
            HttpCookie hsCookie = HttpContext.Request.Cookies["HocSinh"];

            if (gvCookie != null)
            {
                string[] appUser = gvCookie.Value.Split('&');
                return appUser[0].Right(appUser[0].Length - "tenTaiKhoan=".Length).Decrypt();
            }
            else if (hsCookie != null)
            {
                string[] appUser = hsCookie.Value.Split('&');
                return appUser[0].Right(appUser[0].Length - "HoTen=".Length).Decrypt();
            }

            return null;
        }
        //[CustomAuth("gv", "totruong", "hs")]
        [HttpGet]
        public JsonResult GetAllLinks()
        {
            try
            {
                using (UnitOfWork unit = new UnitOfWork())
                {
                    HttpCookieCollection httpCookie = HttpContext.Request.Cookies;

                    string tenTaiKhoan = GetTenTaiKhoan();
                    string strSQL = @"
                                SELECT Description, Link, ShortLink, QRCode, CreatedDate, code
                                FROM tblQRCode
                                WHERE byOwner = @tenTaiKhoan
                                ORDER BY CreatedDate DESC ";

                    var parameters = new DevExpress.Xpo.DB.QueryParameterCollection(new OperandValue(tenTaiKhoan));

                    var dataTable = unit.ExecuteQueryWithMetadata(strSQL,new string[] { "@tenTaiKhoan" }, parameters);

                    var links = dataTable.CastTo<tblQRCode>().Select(row => new
                    {
                        code = row.code,
                        description = row.Description ?? "",
                        originalLink = row.Link ?? "",
                        shortLink = row.ShortLink ?? "",
                        qrCodeData = row.QRCode ?? "",
                        createdDate = (row.CreatedDate==null ? DateTime.Now: row.CreatedDate).ToShortDateString()
                    }).ToList();

                    return Json(new { success = true, links = links }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        //[CustomAuth("gv", "totruong","hs")]
        [HttpPost]
        public JsonResult DeleteLink(string code)
        {
            try
            {
                using (UnitOfWork unit = new UnitOfWork())
                {
                    string strSQL = $"DELETE FROM tblQRCode WHERE code = '{code}'";
                    int result = unit.ExecuteNonQuery(strSQL);

                    return Json(new { success = result > 0 });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        [AllowAnonymous]
        public ActionResult QRRedirect(string code)
        {
            // Tìm link gốc từ database dựa vào shortlink
            string originalLink = GetOriginalLinkByCode(code);

            if (!string.IsNullOrEmpty(originalLink))
            {
                return Redirect(originalLink);
            }
            else
            {
                // Nếu không tìm thấy, redirect về trang chủ hoặc trang lỗi
                return RedirectToAction("Index", "Home");
            }
        }

        //[CustomAuth("gv", "totruong", "hs")]
        [HttpGet]
        public JsonResult makeShortLink(string link, string description)
        {
            // 1. Validate input
            if (string.IsNullOrWhiteSpace(link))
                return Json(new { success = false, message = "Link không hợp lệ" }, JsonRequestBehavior.AllowGet);

            link = link.Trim();
            description = description?.Trim() ?? "";

            // 2. Lấy user
            string tenTaiKhoan = GetTenTaiKhoan();

            using (UnitOfWork unit = new UnitOfWork())
            {
                while (true)
                {
                    string code = GenerateRandomLetters(10);
                    string shortLink = $"https://itexam.online/q/{code}";

                    try
                    {
                        string sql = 
                        string.Format("INSERT INTO [tblQRCode] ([Description], [Link], [ShortLink], [QRCode], [CreatedDate], [byOwner], [easycode], [code]) VALUES  (N'{0}', '{1}', '{2}', '{3}', '{4}', '{5}','{6}','{7}')", description,link,shortLink,"qrcode", DateTime.Now,tenTaiKhoan,"null",code);

                        unit.ExecuteNonQuery(sql);

                        return Json(new
                        {
                            success = true,
                            shortLink = shortLink,
                            code = code
                        }, JsonRequestBehavior.AllowGet);
                    }
                    catch (Exception ex)
                    {
                        // SQL Server duplicate key
                        if (ex.Message.Contains("duplicate key"))
                            continue;

                        throw;
                    }
                }
            }
        }
        private string GenerateRandomLetters(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz23456789";
            using (var rng = RandomNumberGenerator.Create())
            {
                var bytes = new byte[length];
                rng.GetBytes(bytes);

                var result = new char[length];
                for (int i = 0; i < length; i++)
                    result[i] = chars[bytes[i] % chars.Length];

                return new string(result);
            }
        }
        // Method để lấy link gốc từ database
        private string GetOriginalLinkByCode(string code)
        {
            try
            {
                using (UnitOfWork unit = new UnitOfWork())
                {
                    string strSQL = $"SELECT link FROM tblQRCode WHERE code = '{code}'";
                    var result = unit.ExecuteScalar(strSQL);
                    return result?.ToString();
                }
            }
            catch
            {
                return null;
            }
        }
        
        //[CustomAuth("gv","totruong","hs")]
        [HttpPost]
        public void SaveQRCode(string shortLink, string originalLink, string qrCodeDataUrl,string description)
        {
            string strSQL = $"UPDATE tblQRCode SET qrCode = '{qrCodeDataUrl}' WHERE shortlink like '{shortLink}'";
            using (UnitOfWork unit = new UnitOfWork())
            {
                var i= unit.ExecuteNonQuery(strSQL);
            }

        }
    }
}
class tblQRCode
{
    public string code { get; set; }
    public string Description { get; set; }
    public string Link { get; set; }
    public string ShortLink { get; set; }
    public string QRCode { get; set; }
    public DateTime CreatedDate { get; set; }
    public string byOwner { get;set; }
}