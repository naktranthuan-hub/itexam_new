using DevExpress.Xpo;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("gv", "totruong")]
    public class QTKyKTController : Controller
    {
        // GET: QuanTri/QTKyKT
        public ActionResult Index()
        {
            return View();
        }
        public PartialViewResult _popupPhanLoai(string maKyKT)
        {
            using (UnitOfWork unit = new UnitOfWork())
            {
                tblKyKT kyKT = new XPQuery<tblKyKT>(unit).SingleOrDefault(x => x.MaKyKT == maKyKT.ToInt16());
                string[] phanLoaiCauHoi = new string[1];
                if (kyKT != null)
                {
                    phanLoaiCauHoi = kyKT.LuaChonPhanLoaiCauHoi.ToStringArray();
                }
                if (phanLoaiCauHoi.Length == 1)
                {
                    phanLoaiCauHoi = new string[] { "1:0", "2:0", "3:0", "4:0", "5:0", "6:0", "7:0", "8:0", "9:0", "10:0" };
                }
                List<PhanLoaiCauHoi> result = phanLoaiCauHoi.Select(i => new PhanLoaiCauHoi
                {
                    quizType = i.Split(':')[0].ToInt16(),
                    soLuong = i.Split(':')[1].ToInt16(),
                }).Take(7).ToList();
                return PartialView(result);
            }
        }
        //public string RenderPartialToString(string viewName, object model)
        //{
        //    viewName = "_popupPhanLoai";
        //    ViewData.Model = model;
        //    using (var sw = new StringWriter())
        //    {
        //        var viewResult = ViewEngines.Engines.FindPartialView(ControllerContext, viewName);
        //        var viewContext = new ViewContext(ControllerContext, viewResult.View, ViewData, TempData, sw);
        //        viewResult.View.Render(viewContext, sw);
        //        viewResult.ViewEngine.ReleaseView(ControllerContext, viewResult.View);
        //        return sw.GetStringBuilder().ToString();
        //    }
        //}
    }
    public class PhanLoaiCauHoi
    {
        public int quizType { get; set; }
        public int soLuong { get; set; }
    }
}