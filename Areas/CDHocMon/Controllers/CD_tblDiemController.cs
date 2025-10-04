using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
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
    public class CD_tblDiemViewModel
    {
        public int IdDiem { get; set; }
        public int? IdTaiKhoan { get; set; }
        public double Diem { get; set; }
        public bool HoanThanh { get; set; }
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime ThoiGianKetThuc { get; set; }
    }

    [Route("api/CD_tblDiem/{action}", Name = "CD_tblDiemApi")]
    public class BTG_tblDiemController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var cd_tbldiem = _uow.Query<CD_tblDiem>().Select(i => new CD_tblDiemViewModel
            {
                IdDiem = i.IdDiem,
                IdTaiKhoan = i.IdTaiKhoan.IdTaiKhoan,
                Diem = i.Diem,
                HoanThanh = i.HoanThanh,
                ThoiGianBatDau = i.ThoiGianBatDau,
                ThoiGianKetThuc = i.ThoiGianKetThuc
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "IdDiem" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(cd_tbldiem, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new CD_tblDiem(_uow);
            var viewModel = new CD_tblDiemViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.IdDiem });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<CD_tblDiem>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new CD_tblDiemViewModel
            {
                IdDiem = model.IdDiem,
                IdTaiKhoan = model.IdTaiKhoan?.IdTaiKhoan,
                Diem = model.Diem,
                HoanThanh = model.HoanThanh,
                ThoiGianBatDau = model.ThoiGianBatDau,
                ThoiGianKetThuc = model.ThoiGianKetThuc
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
            var model = _uow.GetObjectByKey<CD_tblDiem>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> CD_tblTaiKhoanLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<CD_tblTaiKhoan>()
                         orderby i.TaiKhoan
                         select new
                         {
                             Value = i.IdTaiKhoan,
                             Text = i.TaiKhoan
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string ID_DIEM = nameof(CD_tblDiem.IdDiem);
        const string ID_TAI_KHOAN = nameof(CD_tblDiem.IdTaiKhoan);
        const string DIEM = nameof(CD_tblDiem.Diem);
        const string HOAN_THANH = nameof(CD_tblDiem.HoanThanh);
        const string THOI_GIAN_BAT_DAU = nameof(CD_tblDiem.ThoiGianBatDau);
        const string THOI_GIAN_KET_THUC = nameof(CD_tblDiem.ThoiGianKetThuc);

        private void PopulateViewModel(CD_tblDiemViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID_DIEM))
            {
                viewModel.IdDiem = Convert.ToInt32(values[ID_DIEM]);
            }
            if (values.Contains(ID_TAI_KHOAN))
            {
                viewModel.IdTaiKhoan = values[ID_TAI_KHOAN] != null ? Convert.ToInt32(values[ID_TAI_KHOAN]) : (int?)null;
            }
            if (values.Contains(DIEM))
            {
                viewModel.Diem = Convert.ToDouble(values[DIEM], CultureInfo.InvariantCulture);
            }
            if (values.Contains(HOAN_THANH))
            {
                viewModel.HoanThanh = Convert.ToBoolean(values[HOAN_THANH]);
            }
            if (values.Contains(THOI_GIAN_BAT_DAU))
            {
                viewModel.ThoiGianBatDau = Convert.ToDateTime(values[THOI_GIAN_BAT_DAU]);
            }
            if (values.Contains(THOI_GIAN_KET_THUC))
            {
                viewModel.ThoiGianKetThuc = Convert.ToDateTime(values[THOI_GIAN_KET_THUC]);
            }
        }

        private async Task CopyToModelAsync(CD_tblDiemViewModel viewModel, CD_tblDiem model)
        {
            model.IdDiem = viewModel.IdDiem;
            model.IdTaiKhoan = await _uow.GetObjectByKeyAsync<CD_tblTaiKhoan>(viewModel.IdTaiKhoan);
            model.Diem = viewModel.Diem;
            model.HoanThanh = viewModel.HoanThanh;
            model.ThoiGianBatDau = viewModel.ThoiGianBatDau;
            model.ThoiGianKetThuc = viewModel.ThoiGianKetThuc;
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
