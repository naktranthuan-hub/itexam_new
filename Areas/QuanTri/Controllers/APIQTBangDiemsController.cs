using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
    public class APIQTBangDiemsViewModel
    {
        public int MaBangDiem { get; set; }
        public double Diem { get; set; }
        public int ThoiGianConLai { get; set; }
        public string TenMayTinh { get; set; }
        public int SoLanLamBai { get; set; }
        public bool DaHoanThanh { get; set; }
        public int? HocSinh { get; set; }
        public int? MaKyKT { get; set; }
        public string HoTenHS { get; set; }
    }
    public class BangDiemWithFilterViewModel
    {

        /// <summary>
        /// Mã học sinh
        /// </summary>
        [Display(Name = "Mã học sinh")]
        public int Id { get; set; }
        [Display(Name = "Mã bảng điểm")]
        public int? MaBangDiem { get; set; }
        [Display(Name = "Lớp")]
        public string Lop { get; set; }
        [Display(Name = "Số thứ tự")]
        public int STTTrongLop { get; set; }
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }
        [Display(Name = "Điểm")]
        public double? Diem { get; set; }
        [Display(Name = "Số lần làm bài")]
        public int SoLanLamBai { get; set; }
    }

    [Route("api/APIQTBangDiem/{action}", Name = "APIQTBangDiemApi")]
    public class APIQTBangDiemController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var tblbangdiems = _uow.Query<tblBangDiem>().Select(i => new APIQTBangDiemsViewModel
            {
                MaBangDiem = i.MaBangDiem,
                Diem = i.Diem,
                ThoiGianConLai = i.ThoiGianConLai,
                TenMayTinh = i.TenMayTinh,
                SoLanLamBai = i.SoLanLamBai,
                DaHoanThanh = i.DaHoanThanh,
                HocSinh = i.HocSinh.Id,
                MaKyKT = i.MaKyKT.MaKyKT
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaBangDiem" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblbangdiems, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetHocSinhLoi(DataSourceLoadOptions loadOptions)
        {
            var bangdiems = _uow.Query<tblBangDiem>();
            var tblbangdiems = from t1 in bangdiems
                               from t2 in bangdiems
                               where t1.MaKyKT == t2.MaKyKT && t1.HocSinh == t2.HocSinh && t1.MaBangDiem != t2.MaBangDiem
                               select new APIQTBangDiemsViewModel()
                               {
                                   MaBangDiem = t1.MaBangDiem,
                                   HocSinh = t1.HocSinh.Id,
                                   HoTenHS = t1.HocSinh.HoTen,
                                   SoLanLamBai = t1.SoLanLamBai,
                                   Diem = t1.Diem,
                                   MaKyKT = t1.MaKyKT.MaKyKT
                               };

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaBangDiem" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblbangdiems, loadOptions));
        }
        [HttpGet]
        ///<summary>
        ///Lấy bảng điểm của lớp theo mã kỳ kiểm tra
        ///</summary>
        public HttpResponseMessage GetBangDiemWithFilter(DataSourceLoadOptions loadOptions, string maKyKT)
        {
            List<BangDiemWithFilterViewModel> bangDiems = new List<BangDiemWithFilterViewModel>();
            ApplicationUser user = AuthHelper.GetLoggedInUserInfo();
            SelectedData data = SprocHelper.ExecGetBangDiemByGV_MaKyKT_pro(_uow, user.TenTaiKhoan, maKyKT);
            bangDiems = data.CastTo<BangDiemWithFilterViewModel>();
            return Request.CreateResponse(DataSourceLoader.Load(bangDiems, loadOptions));
        }
        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblBangDiem(_uow);
            var viewModel = new APIQTBangDiemsViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.MaBangDiem });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblBangDiem>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTBangDiemsViewModel
            {
                MaBangDiem = model.MaBangDiem,
                Diem = model.Diem,
                ThoiGianConLai = model.ThoiGianConLai,
                TenMayTinh = model.TenMayTinh,
                SoLanLamBai = model.SoLanLamBai,
                DaHoanThanh = model.DaHoanThanh,
                HocSinh = model.HocSinh?.Id,
                MaKyKT = model.MaKyKT?.MaKyKT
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
            var model = _uow.GetObjectByKey<tblBangDiem>(key, true);
            string sqlDelete = $"delete tblchitietbangdiem where mabangdiem={model.MaBangDiem}";
            try
            {
                _uow.ExecuteNonQuery(sqlDelete);
                _uow.Delete(model);
                await _uow.CommitChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message.ToString());
            }
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblHocSinhsLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblHocSinh>()
                         orderby i.HoTen
                         select new
                         {
                             Value = i.Id,
                             Text = i.HoTen
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> tblKyKTsLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblKyKT>()
                         orderby i.TenKyKT
                         select new
                         {
                             Value = i.MaKyKT,
                             Text = i.TenKyKT
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string MA_BANG_DIEM = nameof(tblBangDiem.MaBangDiem);
        const string DIEM = nameof(tblBangDiem.Diem);
        const string THOI_GIAN_CON_LAI = nameof(tblBangDiem.ThoiGianConLai);
        const string TEN_MAY_TINH = nameof(tblBangDiem.TenMayTinh);
        const string SO_LAN_LAM_BAI = nameof(tblBangDiem.SoLanLamBai);
        const string DA_HOAN_THANH = nameof(tblBangDiem.DaHoanThanh);
        const string HOC_SINH = nameof(tblBangDiem.HocSinh);
        const string MA_KY_KT = nameof(tblBangDiem.MaKyKT);

        private void PopulateViewModel(APIQTBangDiemsViewModel viewModel, IDictionary values)
        {
            if (values.Contains(MA_BANG_DIEM))
            {
                viewModel.MaBangDiem = Convert.ToInt32(values[MA_BANG_DIEM]);
            }
            if (values.Contains(DIEM))
            {
                viewModel.Diem = Convert.ToDouble(values[DIEM], CultureInfo.InvariantCulture);
            }
            if (values.Contains(THOI_GIAN_CON_LAI))
            {
                viewModel.ThoiGianConLai = Convert.ToInt32(values[THOI_GIAN_CON_LAI]);
            }
            if (values.Contains(TEN_MAY_TINH))
            {
                viewModel.TenMayTinh = Convert.ToString(values[TEN_MAY_TINH]);
            }
            if (values.Contains(SO_LAN_LAM_BAI))
            {
                viewModel.SoLanLamBai = Convert.ToInt32(values[SO_LAN_LAM_BAI]);
            }
            if (values.Contains(DA_HOAN_THANH))
            {
                viewModel.DaHoanThanh = Convert.ToBoolean(values[DA_HOAN_THANH]);
            }
            if (values.Contains(HOC_SINH))
            {
                viewModel.HocSinh = values[HOC_SINH] != null ? Convert.ToInt32(values[HOC_SINH]) : (int?)null;
            }
            if (values.Contains(MA_KY_KT))
            {
                viewModel.MaKyKT = values[MA_KY_KT] != null ? Convert.ToInt32(values[MA_KY_KT]) : (int?)null;
            }
        }

        private async Task CopyToModelAsync(APIQTBangDiemsViewModel viewModel, tblBangDiem model)
        {
            model.MaBangDiem = viewModel.MaBangDiem;
            model.Diem = viewModel.Diem;
            model.ThoiGianConLai = viewModel.ThoiGianConLai;
            model.TenMayTinh = viewModel.TenMayTinh;
            model.SoLanLamBai = viewModel.SoLanLamBai;
            model.DaHoanThanh = viewModel.DaHoanThanh;
            model.HocSinh = await _uow.GetObjectByKeyAsync<tblHocSinh>(viewModel.HocSinh);
            model.MaKyKT = await _uow.GetObjectByKeyAsync<tblKyKT>(viewModel.MaKyKT);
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
