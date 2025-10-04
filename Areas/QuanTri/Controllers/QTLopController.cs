using System.Web.Mvc;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("totruong")]
    public class QTLopController : Controller
    {
        // GET: QuanTri/QTLop
        public ActionResult Index()
        {
            return View();
        }
    }
}