using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("totruong")]
    public class QTGiaoVienController : Controller
    {
        // GET: QuanTri/QTPhanCong
        public ActionResult Index()
        {
            return View();
        }
        public ActionResult PhanCong()
        {
            return View();
        }
    }
}