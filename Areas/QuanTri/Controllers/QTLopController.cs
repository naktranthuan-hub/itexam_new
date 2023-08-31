using Newtonsoft.Json.Converters;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Runtime.Serialization;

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