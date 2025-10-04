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
    public class APIQTLopViewModel
    {
        [Display(Name = "Mã lớp")]
        public int MaLop { get; set; }
        [Display(Name = "Tên lớp")]
        public string TenLop { get; set; }
        [Display(Name = "Khối")]
        public int Khoi { get; set; }
        [Display(Name = "Giáo viên giảng dạy")]
        public string TenTaiKhoan { get; set; }
        public string MaTruong { get; set; }
    }

    [Route("api/APIQTLop/{action}", Name = "APIQTLopApi")]
    public class APIQTLopController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tbllops = _uow.Query<tblLop>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower()).Select(i => new APIQTLopViewModel
            {
                MaLop = i.MaLop,
                TenLop = i.TenLop,
                Khoi = i.Khoi,
                TenTaiKhoan = i.TenTaiKhoan.TenTaiKhoan,
                MaTruong = i.MaTruong.MaTruong
            }).OrderBy(o => o.Khoi).ThenBy(o => o.TenLop);

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaLop" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbllops, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> GetGV(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tblTaiKhoanGV = _uow.Query<tblTaiKhoanGV>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower()).Select(i => new
            {
                TenHienThi = i.TenHienThi,
                TenTaiKhoan = i.TenTaiKhoan
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaLop" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblTaiKhoanGV, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetByGV(DataSourceLoadOptions loadOptions, string tenTaiKhoan, string maTruong)
        {
            string role = _uow.Query<tblTaiKhoanGV>().Single(x => x.TenTaiKhoan == tenTaiKhoan).RoleType;
            if (role == null || role != "bgh")
            {
                var tbllops = _uow.Query<tblLop>().Where(x => x.TenTaiKhoan.TenTaiKhoan == tenTaiKhoan).Select(i => new
                {
                    Value = i.MaLop,
                    Text = i.TenLop,
                    i.Khoi,
                }).OrderBy(x => x.Text);
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbllops, loadOptions));
            }
            else
            {
                var tbllops = _uow.Query<tblLop>().Where(x => (x.MaTruong.MaTruong == maTruong && x.TenTaiKhoan != null)).Select(i => new
                {
                    Value = i.MaLop,
                    Text = i.TenLop,
                    i.Khoi,
                }).OrderBy(x => x.Text);
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbllops, loadOptions));
            }
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetKhoiForAddLop(DataSourceLoadOptions loadOptions, string matruong)
        {
            int cap = _uow.Query<tblDSTruongTHCS>().Single(x => x.MaTruong == matruong).Cap;
            var khoi = _uow.Query<tblKhoi>().Where(x => x.Cap == cap).Select(x => new
            {
                Value = x.Khoi,
                Text = "Khối " + x.Khoi,
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaLop" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(khoi, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetKhoi(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tbllops = _uow.Query<tblLop>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower()).Select(i => new
            {
                Value = i.Khoi.ToString(),
                Text = i.Khoi.ToString()
            }).Distinct();

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaLop" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbllops, loadOptions));
        }
        [HttpGet]
        public HttpResponseMessage GetKhoi2(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tbllops = _uow.Query<tblLop>().Where(x => x.MaTruong.MaTruong == matruong).Select(i => new Value_Text
            {
                Value = i.Khoi.ToString(),
                Text = i.Khoi.ToString(),
            }).Distinct().ToList();
            return Request.CreateResponse(DataSourceLoader.Load(tbllops, loadOptions));
        }
        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblLop(_uow);
            var viewModel = new APIQTLopViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            System.Web.HttpCookie user = System.Web.HttpContext.Current.Request.Cookies["User"];
            string matruong = user.Values["MaTruong"];
            values.Add("MaTruong", matruong);
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.MaLop });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblLop>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTLopViewModel
            {
                MaLop = model.MaLop,
                TenLop = model.TenLop,
                Khoi = model.Khoi,
                TenTaiKhoan = model.TenTaiKhoan?.TenTaiKhoan,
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
            var model = _uow.GetObjectByKey<tblLop>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblTaiKhoanGVsLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblTaiKhoanGV>()
                         orderby i.TenHienThi
                         select new
                         {
                             Value = i.TenTaiKhoan,
                             Text = i.TenHienThi
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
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

        const string MA_LOP = nameof(tblLop.MaLop);
        const string TEN_LOP = nameof(tblLop.TenLop);
        const string KHOI = nameof(tblLop.Khoi);
        const string TEN_TAI_KHOAN = nameof(tblLop.TenTaiKhoan);
        const string MA_TRUONG = nameof(tblLop.MaTruong);

        private void PopulateViewModel(APIQTLopViewModel viewModel, IDictionary values)
        {
            if (values.Contains(MA_LOP))
            {
                viewModel.MaLop = Convert.ToInt32(values[MA_LOP]);
            }
            if (values.Contains(TEN_LOP))
            {
                viewModel.TenLop = Convert.ToString(values[TEN_LOP]);
            }
            if (values.Contains(KHOI))
            {
                viewModel.Khoi = Convert.ToInt32(values[KHOI]);
            }
            if (values.Contains(TEN_TAI_KHOAN))
            {
                viewModel.TenTaiKhoan = Convert.ToString(values[TEN_TAI_KHOAN]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
        }

        private async Task CopyToModelAsync(APIQTLopViewModel viewModel, tblLop model)
        {
            model.MaLop = viewModel.MaLop;
            model.TenLop = viewModel.TenLop;
            model.Khoi = viewModel.Khoi;
            model.TenTaiKhoan = await _uow.GetObjectByKeyAsync<tblTaiKhoanGV>(viewModel.TenTaiKhoan);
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
