using DevExpress.Xpo;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    [CustomAuth("hs")]
    public class GameController : Controller
    {
        private UnitOfWork unit = new UnitOfWork();
        // GET: Game
        public ActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public JsonResult GetAccoutInfo()
        {
            long GamePoint = unit.GetObjectByKey<tblHocSinh>(AuthHelper.GetLoggedInUserInfo().Id).GamePoint;
            return Json(new { user = AuthHelper.GetLoggedInUserInfo(), gamePoint = GamePoint }, JsonRequestBehavior.AllowGet);
        }
    }
}