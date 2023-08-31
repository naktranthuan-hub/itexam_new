using DevExpress.Xpo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using TracNghiemHocSinh.Areas.QuanTri.Controllers;

namespace TracNghiemHocSinh.Controllers
{
    [CustomAuth("hs")]
    public class XemBaiLamController : Controller
    {
        // GET: XemBaiLam
        
        public ActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public ActionResult GetChiTietBaiLam(string chiTietId)
        {
            using (UnitOfWork unit = new UnitOfWork())
            {
                if (chiTietId == null) return PartialView(new BaiLamTuLuanModel());
                string strSQL = "Select ch.NoiDung, ct.Id as ChiTietId,HoTen,hs.Lop, DapAnHocSinhChon, NhanXetCuaGV " +
                                "From tblChiTietBangDiem ct, tblBangDiem bd, tblHocSinh hs, tblCauHoi ch " +
                                $"Where ch.Id = ct.MaCauHoi and hs.Id=bd.HocSinh and ct.MaBangDiem = bd.MaBangDiem and ct.Id={chiTietId}";
                var data = unit.ExecuteQueryWithMetadata(strSQL);
                if (data == null) return PartialView();

                List<BaiLamTuLuanModel> bangdiem = data.CastTo<BaiLamTuLuanModel>();
                BaiLamTuLuanModel model = bangdiem.FirstOrDefault();
                if (model == null) return PartialView(new BaiLamTuLuanModel());
                return PartialView(model);
            }
        }
    }
}