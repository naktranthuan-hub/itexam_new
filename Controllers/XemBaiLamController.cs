using DevExpress.Xpo;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Web.Mvc;
using TracNghiemHocSinh.Areas.QuanTri.Controllers;
using TracNghiemHocSinh.dbTracNghiem;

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
        public async System.Threading.Tasks.Task<ActionResult> GetChiTietBaiLam(string chiTietId)
        {
            using (UnitOfWork unit = new UnitOfWork())
            {
                if (chiTietId == null) return PartialView(new BaiLamTuLuanModel());
                string strSQL = "Select ch.NoiDung, ch.NoiDungPicPath,ch.QuizType, ch.DapAn as fileType, ct.Id as ChiTietId,HoTen,hs.Lop, DapAnHocSinhChon, NhanXetCuaGV " +
                                "From tblChiTietBangDiem ct, tblBangDiem bd, tblHocSinh hs, tblCauHoi ch " +
                                $"Where ch.Id = ct.MaCauHoi and hs.Id=bd.HocSinh and ct.MaBangDiem = bd.MaBangDiem and ct.Id={chiTietId}";
                var data = unit.ExecuteQueryWithMetadata(strSQL);
                if (data == null) return PartialView();

                List<BaiLamTuLuanModel> bangdiem = data.CastTo<BaiLamTuLuanModel>();
                BaiLamTuLuanModel model = bangdiem.FirstOrDefault();
                if (model == null) return PartialView(new BaiLamTuLuanModel());

                ResultFile result = JsonConvert.DeserializeObject<ResultFile>(model.DapAnHocSinhChon);

                SharePointHelper sharePointHelper = new SharePointHelper();
                result.previewLink =await sharePointHelper.GetEmbedLink(result.fileId);
                model.DapAnHocSinhChon = JsonConvert.SerializeObject(result);
                return PartialView(model);
            }
        }
    }
}