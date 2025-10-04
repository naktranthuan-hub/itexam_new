using DevExpress.Charts.Native;
using DevExpress.Xpo;
using DevExpress.XtraPrinting.Native;
using Microsoft.Ajax.Utilities;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    [Route("tailieuonline")]
    public class TaiLieuOnlineController : Controller
    {
        // GET: TaiLieuOnline
        public ActionResult Index()
        {
            return View();
        }
        public ViewResult HocSinh()
        {
            return View();
        }
        public ViewResult GiaoVien()
        {
            return View();
        }
        public PartialViewResult part_NoiDungHocSinh_Button()
        {
            return PartialView();
        }
        public PartialViewResult part_NoiDungHocSinh(int lop = 6)
        {
            return PartialView(lop);
        }
        public PartialViewResult part_NoiDungGiaoVien_Button()
        {
            return PartialView();
        }
        public PartialViewResult part_NoiDungGiaoVien(string to)
        {
            return PartialView("part_NoiDungGiaoVien", to);
        }
        public async Task<ViewResult> QuanTriTaiLieu()
        {
            List<ThongTinGiaoVienViewModel> result = new List<ThongTinGiaoVienViewModel>();
            using(HttpClient client = new HttpClient())
            {
                // Lấy base URL của ứng dụng
                var baseUrl = $"{Request.Url.Scheme}://{Request.Url.Authority}";
                var apiUrl = $"{baseUrl}/api/API_tblTaiLieuOnlines/getListTaiLieu";

                // Gọi API
                var response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    var jsonContent = await response.Content.ReadAsStringAsync();
                    result = JsonConvert.DeserializeObject<List<ThongTinGiaoVienViewModel>>(jsonContent);
                    return View(result);
                }
                else
                {
                    ViewBag.ErrorMessage = "Không thể tải dữ liệu từ API";
                    return View();
                }
            }
        }
        public ViewResult Dashboard()
        {
            return View();
        }
        [HttpGet]
        public async Task<ActionResult> GetFolderIDWithLink(string link, bool folderGV=false)
        {
            if (link == null) return null;
            SharePointTaiLieuHelper helper = new SharePointTaiLieuHelper();
            UnitOfWork unit = new UnitOfWork();
            List<string> dsDB = new List<string>();
            string parentFolderName = "";
            string folderId = "";
            if(folderGV==true)
            {
                //Lấy toàn bộ thông tin của các thư mục đang có trong các thư mục "Học liệu điện tử giáo viên❤️‍🔥"
                dsDB = unit.Query<tblTaiLieuLink>().Where(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit).Select(x => x.TenGV).Distinct().ToList();
                parentFolderName = "Học liệu điện tử giáo viên❤️‍🔥";
                folderId = await helper.GetIDWithLink(link, parentFolderName, dsDB);
            }
            else
            {
                dsDB = unit.Query<tblTaiLieuLink>().Where(x => x.TypeOfLink == TypeOfLink.HocSinh).Select(x => x.TenGV).Distinct().ToList();
                parentFolderName = "Học liệu điện tử";
                folderId = await helper.GetIDWithLink(link, parentFolderName, dsDB);
            }    
                return Content(folderId);
        }
        [HttpGet]
        public async Task<JsonResult> GetExpireDate(string link)
        {

            UnitOfWork unit = new UnitOfWork();

            SharePointTaiLieuHelper helper = new SharePointTaiLieuHelper();
            // Logic lấy ExpireDate từ SharePoint (nếu có)
            DateTime? expireDate = null;
            //string link = "01TWI7D3LJDGVNMBHRVBD2BLY2ZOBIJ3AB|f208290a-2d55-4246-bff7-18f205d9d427";

            expireDate = await helper.GetPermissionExpiration(link.Split('|')[0], link.Split('|')[1]);
            return new JsonResult
            {
                Data = new
                {
                    fileID = link,
                    expireDate = expireDate?.ToString("yyyy-MM-dd"), // Format để JS dễ đọc
                    status = "success"
                },
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };
        }
    }
}