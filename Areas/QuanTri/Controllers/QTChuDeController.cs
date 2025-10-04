using System.Web.Mvc;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("gv", "totruong")]
    public class QTChuDeController : Controller
    {
        // GET: QuanTri/QTChuDe
        public ActionResult Index()
        {
            return View();
        }
    }
}