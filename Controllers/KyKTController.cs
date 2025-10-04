using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.ModelBinding;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    // If you need to use Data Annotation attributes, attach them to this view model instead of an XPO data model.
    public class DSBangDiem
    {
        public DSBangDiem()
        {
            data = new List<BangDiem>();
        }
        /// <summary>
        /// Dữ liệu được DeserializeObject từ JSon của API
        /// </summary>
        public List<BangDiem> data { get; set; }
    }
    public class BangDiem
    {
        public int MaBangDiem { get; set; }
        public double Diem { get; set; }
        public int ThoiGianConLai { get; set; }
        public string TenMayTinh { get; set; }
        public int SoLanLamBai { get; set; }
        public bool DaHoanThanh { get; set; }
        public int HocSinh { get; set; }
        public int MaKyKT { get; set; }
    }
    public class KyKTViewModel
    {
        [Display(Name = "Mã kiểm tra")]
        public string MaKyKT { get; set; }

        [Display(Name = "Tên kỳ kiểm tra")]
        public string TenKyKT { get; set; }
        public bool ChoPhepKT { get; set; }
        public string MatMa { get; set; }

        [Display(Name = "Hệ số")]
        public short HeSo { get; set; }
        [Display(Name = "Tổng số câu hỏi")]
        public short TongSoCauHoi { get; set; }

        [Display(Name = "Tên trường")]
        public string MaTruong { get; set; }

        [Display(Name = "TGLB (phút)")]
        public int ThoiGianLamBai { get; set; }
        public bool DaLamBai { get; set; }
        [Display(Name = "Điểm")]
        public string Diem { get; set; }
        public short OrderNo { get; set; }
        public string HocKy { get; set; }
        public string OnTap_KiemTra { get; set; }
        public bool HienThiDiem { get; set; }
    }

    [Route("api/KyKT/{action}", Name = "KyKTApi")]
    public class KyKTController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public HttpResponseMessage Get(string mahocsinh, string matruong, DataSourceLoadOptions loadOptions)
        {
            try
            {
                //var bangdiem = _uow.Query<tblBangDiem>().Where(x => x.HocSinh.Id.ToString() == mahocsinh).Single();
                var bangdiem = _uow.ExecuteQueryWithMetadata($"select t1.* from tblbangdiem t1, tblbangdiem t2 where t1.hocsinh=t2.hocsinh and t1.makykt=t2.makykt and t1.MaBangDiem!=t2.MaBangDiem and t1.HocSinh={mahocsinh}");
                List<BangDiem> diem = bangdiem.CastTo<BangDiem>();

                if (diem.Count > 1) return Request.CreateErrorResponse(HttpStatusCode.Conflict, "Lỗi có nhiều hơn 1 bảng điểm cho 1 kỳ kiểm tra");
                //string strSQL = $"select MaKyKT,TenKyKT,ChoPhepKT, MatMa, HeSo, TongSoCauHoi, ThoiGianLamBai,MaTruong, (select count(*) from tblbangdiem bd where bd.hocsinh={mahocsinh} ";
                //strSQL += $"and bd.makykt=k.MaKyKT) as DaLamBai,(select diem from tblbangdiem bd where bd.hocsinh={mahocsinh} and bd.makykt=k.makykt  ) as Diem ";
                //strSQL += $"from tblkykt k where k.matruong='nak' and (chophepkt=1 or (select count(*) from tblbangdiem bd where bd.hocsinh={mahocsinh} and bd.makykt=k.makykt)>0)";
                //var exeSQL = _uow.ExecuteQueryWithMetadata(strSQL);
                var exeSQL = _uow.ExecuteQueryWithMetadata("EXEC GetKyKTByHocSinh " + mahocsinh + ",'" + matruong + "'");
                List<KyKTViewModel> tblkykts = exeSQL.CastTo<KyKTViewModel>();

                foreach (KyKTViewModel tblkk in tblkykts)
                {
                    tblkk.HocKy = tblkk.TenKyKT.Left(4).Trim();
                    tblkk.OnTap_KiemTra = (tblkk.TenKyKT.IndexOf("Ôn tập") > 0 || tblkk.TenKyKT.IndexOf("ôn tập") > 0) ? "Ôn tập" : "Kiểm tra";
                    tblkk.MaKyKT = tblkk.MaKyKT.ToString().Encrypt();
                    tblkk.MatMa = tblkk.MatMa.ToString().Encrypt();
                    tblkk.Diem = tblkk.HienThiDiem == true ? (tblkk.Diem == null ? "Chưa có" : (tblkk.Diem == "-1" ? "Đang làm" : tblkk.Diem.ToString())) : "Đã làm bài";
                }
                return Request.CreateResponse(DataSourceLoader.Load(tblkykts, loadOptions));
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.Conflict, ex.Message);
            }
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblKyKT(_uow);
            var viewModel = new KyKTViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.MaKyKT });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblKyKT>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new KyKTViewModel
            {
                MaKyKT = model.MaKyKT.ToString().Encrypt(),
                TenKyKT = model.TenKyKT,
                ChoPhepKT = model.ChoPhepKT,
                MatMa = model.MatMa,
                HeSo = model.HeSo,
                TongSoCauHoi = model.TongSoCauHoi,
                MaTruong = model.MaTruong?.MaTruong
            };

            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.OK);
        }

        [HttpDelete]
        public async Task Delete(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblKyKT>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblDSTruongTHCSLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblDSTruongTHCS>()
                         orderby i.TenTruong
                         select new
                         {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string MA_KY_KT = nameof(tblKyKT.MaKyKT);
        const string TEN_KY_KT = nameof(tblKyKT.TenKyKT);
        const string CHO_PHEP_KT = nameof(tblKyKT.ChoPhepKT);
        const string MAT_MA = nameof(tblKyKT.MatMa);
        const string HE_SO = nameof(tblKyKT.HeSo);
        const string TONG_SO_CAU_HOI = nameof(tblKyKT.TongSoCauHoi);
        const string MA_TRUONG = nameof(tblKyKT.MaTruong);

        private void PopulateViewModel(KyKTViewModel viewModel, IDictionary values)
        {
            if (values.Contains(MA_KY_KT))
            {
                viewModel.MaKyKT = Convert.ToString(values[MA_KY_KT]);
            }
            if (values.Contains(TEN_KY_KT))
            {
                viewModel.TenKyKT = Convert.ToString(values[TEN_KY_KT]);
            }
            if (values.Contains(CHO_PHEP_KT))
            {
                viewModel.ChoPhepKT = Convert.ToBoolean(values[CHO_PHEP_KT]);
            }
            if (values.Contains(MAT_MA))
            {
                viewModel.MatMa = Convert.ToString(values[MAT_MA]);
            }
            if (values.Contains(HE_SO))
            {
                viewModel.HeSo = Convert.ToInt16(values[HE_SO]);
            }
            if (values.Contains(TONG_SO_CAU_HOI))
            {
                viewModel.TongSoCauHoi = Convert.ToInt16(values[TONG_SO_CAU_HOI]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
        }

        private async Task CopyToModelAsync(KyKTViewModel viewModel, tblKyKT model)
        {
            model.MaKyKT = Convert.ToInt32(viewModel.MaKyKT);
            model.TenKyKT = viewModel.TenKyKT;
            model.ChoPhepKT = viewModel.ChoPhepKT;
            model.MatMa = viewModel.MatMa;
            model.HeSo = viewModel.HeSo;
            model.TongSoCauHoi = viewModel.TongSoCauHoi;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(viewModel.MaTruong);
        }

        private string GetFullErrorMessage(ModelStateDictionary modelState)
        {
            var messages = new List<string>();

            foreach (var entry in modelState)
            {
                foreach (var error in entry.Value.Errors)
                    messages.Add(error.ErrorMessage);
            }

            return String.Join(" ", messages);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _uow.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
