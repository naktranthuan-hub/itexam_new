using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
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
    public class ChiTietBangDiemsViewModel
    {
        public int Id { get; set; }
        public int? MaCauHoi { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public bool HoanThanh { get; set; }
        public int? MaBangDiem { get; set; }
        public int MaKyKT { get; set; }
        public int STT { get; set; }
        public int quizType { get; set; }
        public string fileType { get; set; }
    }

    [Route("api/ChiTietBangDiems/{action}", Name = "ChiTietBangDiemsApi")]
    public class ChiTietBangDiemsController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(int mabangdiem, int makykt, DataSourceLoadOptions loadOptions)
        {
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(makykt);
            //if (kyKT.LienKetNgoai == true) return Request.CreateResponse(HttpStatusCode.OK, new { noidung = "Liên kết ngoài không có dữ liệu" });
            if (kyKT != null)
            {

                var tblchitietbangdiems = _uow.Query<tblChiTietBangDiem>()
                .Where(x => x.MaBangDiem.MaBangDiem == mabangdiem)
                .Select(r => new ChiTietBangDiemsViewModel
                {
                    Id = r.Id,
                    MaCauHoi = r.MaCauHoi.Id,
                    DapAnHocSinhChon = XuLy.ngatDong(r.MaCauHoi, r.DapAnHocSinhChon),
                    HoanThanh = r.HoanThanh,
                    MaBangDiem = r.MaBangDiem.MaBangDiem,
                    MaKyKT = r.MaKyKT,
                    quizType = r.quizType,
                    fileType = r.MaCauHoi.quizType == (short)QuizType.TuLuan ? r.MaCauHoi.DapAn :r.quizType.ToQuizType()
                });
                // If you work with a large amount of data, consider specifying the PaginateViaPrimaryKey and PrimaryKey properties.
                // In this case, keys and data are loaded in separate queries. This can make the SQL execution plan more efficient.
                // Refer to the topic https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
                // loadOptions.PrimaryKey = new[] { "Id" };
                // loadOptions.PaginateViaPrimaryKey = true;
                loadOptions.Take = tblchitietbangdiems.Count();
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblchitietbangdiems, loadOptions));

            }
            return null;
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblChiTietBangDiem(_uow);
            var viewModel = new ChiTietBangDiemsViewModel();
            string v = form.Get("values");
            var values = JsonConvert.DeserializeObject<IDictionary>(v);

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.Id });
        }

        /// <summary>
        /// Cập nhật dữ liệu cho chi tiết bảng điểm
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPut]//Cập nhật dữ liệu
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblChiTietBangDiem>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new ChiTietBangDiemsViewModel
            {
                Id = model.Id,
                MaCauHoi = model.MaCauHoi?.Id,
                DapAnHocSinhChon = model.DapAnHocSinhChon,
                HoanThanh = model.HoanThanh,
                MaBangDiem = model.MaBangDiem?.MaBangDiem,
                MaKyKT = model.MaKyKT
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

        [HttpGet]
        public async Task<HttpResponseMessage> tblCauHoisLookup(int makykt, DataSourceLoadOptions loadOptions)
        {
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(makykt);

            var lookup = from i in _uow.Query<tblCauHoi>()
                         orderby i.NoiDung
                         select new
                         {
                             Value = i.Id,
                             Text = i.NoiDung
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));

        }

        [HttpGet]
        public async Task<HttpResponseMessage> tblBangDiemsLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblBangDiem>()
                         orderby i.TenMayTinh
                         select new
                         {
                             Value = i.MaBangDiem,
                             Text = i.TenMayTinh
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }
        #region
        const string ID = nameof(tblChiTietBangDiem.Id);
        const string MA_CAU_HOI = nameof(tblChiTietBangDiem.MaCauHoi);
        const string DAP_AN_HOC_SINH_CHON = nameof(tblChiTietBangDiem.DapAnHocSinhChon);
        const string HOAN_THANH = nameof(tblChiTietBangDiem.HoanThanh);
        const string MA_BANG_DIEM = nameof(tblChiTietBangDiem.MaBangDiem);
        const string MA_KY_KT = nameof(tblChiTietBangDiem.MaKyKT);

        private void PopulateViewModel(ChiTietBangDiemsViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID))
            {
                viewModel.Id = Convert.ToInt32(values[ID]);
            }
            if (values.Contains(MA_CAU_HOI))
            {
                viewModel.MaCauHoi = values[MA_CAU_HOI] != null ? Convert.ToInt32(values[MA_CAU_HOI]) : (int?)null;
            }
            if (values.Contains(DAP_AN_HOC_SINH_CHON))
            {
                viewModel.DapAnHocSinhChon = Convert.ToString(values[DAP_AN_HOC_SINH_CHON]);
            }
            if (values.Contains(HOAN_THANH))
            {
                viewModel.HoanThanh = Convert.ToBoolean(values[HOAN_THANH]);
            }
            if (values.Contains(MA_BANG_DIEM))
            {
                viewModel.MaBangDiem = values[MA_BANG_DIEM] != null ? Convert.ToInt32(values[MA_BANG_DIEM]) : (int?)null;
            }
            if (values.Contains(MA_KY_KT))
            {
                viewModel.MaKyKT = Convert.ToInt32(values[MA_KY_KT]);
            }
        }

        private async Task CopyToModelAsync(ChiTietBangDiemsViewModel viewModel, tblChiTietBangDiem model)
        {
            model.Id = viewModel.Id;
            model.MaCauHoi = await _uow.GetObjectByKeyAsync<tblCauHoi>(viewModel.MaCauHoi);
            model.DapAnHocSinhChon = viewModel.DapAnHocSinhChon;
            model.HoanThanh = viewModel.HoanThanh;
            model.MaBangDiem = await _uow.GetObjectByKeyAsync<tblBangDiem>(viewModel.MaBangDiem);
            model.MaKyKT = viewModel.MaKyKT;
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
        #endregion
    }
}
