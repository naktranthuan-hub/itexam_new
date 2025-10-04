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
    public class APIQTMonHocsViewModel
    {
        public string MaMonHoc { get; set; }
        public string TenMonHoc { get; set; }
        public bool Show { get; set; }
        public string MaTruong { get; set; }
    }

    [Route("api/APIQTMonHocs/{action}", Name = "APIQTMonHocsApi")]
    public class APIQTMonHocsController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tblmonhocs = _uow.Query<tblMonHoc>().Where(i => i.MaTruong == matruong).Select(i => new APIQTMonHocsViewModel
            {
                MaMonHoc = i.MaMonHoc,
                TenMonHoc = i.TenMonHoc,
                Show = i.Show,
                MaTruong = i.MaTruong
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaMonHoc" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblmonhocs, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblMonHoc(_uow);
            var viewModel = new APIQTMonHocsViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.MaMonHoc });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToString(form.Get("key"));
            var model = _uow.GetObjectByKey<tblMonHoc>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTMonHocsViewModel
            {
                MaMonHoc = model.MaMonHoc,
                TenMonHoc = model.TenMonHoc,
                Show = model.Show,
                MaTruong = model.MaTruong
            };

            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.OK);
        }

        [HttpDelete]
        public async Task Delete(FormDataCollection form)
        {
            var key = Convert.ToString(form.Get("key"));
            var model = _uow.GetObjectByKey<tblMonHoc>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string MA_MON_HOC = nameof(tblMonHoc.MaMonHoc);
        const string TEN_MON_HOC = nameof(tblMonHoc.TenMonHoc);
        const string SHOW = nameof(tblMonHoc.Show);
        const string MA_TRUONG = nameof(tblMonHoc.MaTruong);

        private void PopulateViewModel(APIQTMonHocsViewModel viewModel, IDictionary values)
        {
            if (values.Contains(MA_MON_HOC))
            {
                viewModel.MaMonHoc = Convert.ToString(values[MA_MON_HOC]);
            }
            if (values.Contains(TEN_MON_HOC))
            {
                viewModel.TenMonHoc = Convert.ToString(values[TEN_MON_HOC]);
            }
            if (values.Contains(SHOW))
            {
                viewModel.Show = Convert.ToBoolean(values[SHOW]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
        }

        private void CopyToModel(APIQTMonHocsViewModel viewModel, tblMonHoc model)
        {
            model.MaMonHoc = viewModel.MaMonHoc;
            model.TenMonHoc = viewModel.TenMonHoc;
            model.Show = viewModel.Show;
            model.MaTruong = viewModel.MaTruong;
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
