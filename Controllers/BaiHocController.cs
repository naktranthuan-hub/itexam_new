using DevExpress.DataAccess.Native.EntityFramework;
using DevExpress.Web;
using DevExpress.Web.ASPxHtmlEditor;
using DevExpress.Web.Internal;
using DevExpress.Web.Internal.XmlProcessor;
using DevExpress.Web.Mvc;
using DevExpress.Xpo;
using DevExpress.Xpo.Helpers;
using DevExpress.XtraPrinting;
using Microsoft.Ajax.Utilities;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using System.Web.WebPages;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    public class BaiHocController : Controller
    {
        int maxNumberOfBaiHoc = 9;
        static int numberOfPage;
        // GET: BaiHoc
        public ActionResult Index()
        {
            return View();
                
        }
        public PartialViewResult Content(int page=1, string searchString = null)
        {
            searchString=searchString=="undefined"?"":searchString;
            using (UnitOfWork unit = new UnitOfWork())
            {
                List<BaiHoc> baiHocs = new List<BaiHoc>();
                var iqueryable = unit.Query<tblBaiHoc>().Select(x => new BaiHoc()
                {
                    BaiHocId = x.BaiHocId,
                    NoiDung = x.NoiDung.HtmlToString(500),
                    TieuDe = x.TieuDe,
                    Show = x.Show,
                }).Where(x => x.Show == true);
                if (searchString != null && searchString != "") iqueryable = iqueryable.Where(x => x.TieuDe.Contains(searchString) || x.NoiDung.Contains(searchString));

                baiHocs = iqueryable.OrderBy(x => x.BaiHocId).Take(maxNumberOfBaiHoc).Skip(maxNumberOfBaiHoc * (page - 1)).ToList();

                numberOfPage = iqueryable.Count();

                return PartialView(baiHocs);
            }
        }
        public PartialViewResult Chatbot()
        {
            bool chuadangnhap = false;
            if (AuthHelper.GetLoggedInUserInfo() == null) chuadangnhap = true;
            return PartialView(chuadangnhap);
        }
        public ActionResult Chatbot_Init()
        {
            bool chuadangnhap=false;
            if (AuthHelper.GetLoggedInUserInfo() == null)  chuadangnhap= true;
            return PartialView(chuadangnhap);
        }
        public PartialViewResult Paging()
        {
                int countOfBaiHoc = numberOfPage;// unit.Query<tblBaiHoc>().Count();
                int countOfPage = countOfBaiHoc / maxNumberOfBaiHoc +(countOfBaiHoc%maxNumberOfBaiHoc==0?0:1);
                return PartialView(countOfPage);
        }
        [HttpGet]
        public ActionResult NoiDungBaiHoc(int BaiHocId)
        {
            //Tìm kiếm bài học theo BaiHocId
            using(UnitOfWork unit = new UnitOfWork())
            {
                BaiHoc baiHoc = unit.Query<tblBaiHoc>().Where(x => x.BaiHocId == BaiHocId).SingleOrDefault().CastTo<BaiHoc>();
                baiHoc.Views += 1;
                string strSQL = $"Update tblBaiHoc Set Views=Views+1 Where BaiHocId = {BaiHocId}";
                unit.ExecuteNonQuery(strSQL);

                return PartialView(baiHoc);
            }
        }
    }

    public class BaiHoc
    {
        public int BaiHocId { get; set; }
        [Required(ErrorMessage ="Nhập tiêu đề bài học")]
        public string TieuDe { get; set; }
        [Required(ErrorMessage ="Nhập nội dung bài học")]
        public string NoiDung { get; set; }
        public DateTime CreateTime { get; set; }
        public string FormattedCreateTime
        {
            get { return CreateTime.ToShortDateString(); }
            set { CreateTime = DateTime.Parse(value); }
        }
        public DateTime ModifyTime { get; set; }
        [DefaultValue(false)]
        public bool Show { get; set; }
        [DefaultValue("Giáo viên NAK")]
        public string Owner { get; set; }
        public string Tags { get; set; }
        public int Views { get; set; }
    }
}