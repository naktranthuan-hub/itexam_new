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
    public class APIQTChuDeViewModel
    {
        public int ChuDeId { get; set; }
        public string NoiDung { get; set; }
        public string TenChuDe { get; set; }
        public string MaTruong { get; set; }
        public string MaMonHoc { get; set; }
    }

    [Route("api/APIQTChuDe/{action}", Name = "APIQTChuDeApi")]
    [CustomAuth("gv", "totruong", "mangluoi")]
    public class APIQTChuDeController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tblchudes = _uow.Query<tblChuDe>().Where(x => x.MaTruong == matruong).Select(i => new APIQTChuDeViewModel
            {
                ChuDeId = i.ChuDeId,
                NoiDung = i.NoiDung,
                TenChuDe = i.TenChuDe,
                MaTruong = i.MaTruong,
                MaMonHoc = i.MaMonHoc
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "ChuDeId" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblchudes, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblChuDe(_uow);
            var viewModel = new APIQTChuDeViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.ChuDeId });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblChuDe>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTChuDeViewModel
            {
                ChuDeId = model.ChuDeId,
                NoiDung = model.NoiDung,
                TenChuDe = model.TenChuDe,
                MaTruong = model.MaTruong,
                MaMonHoc = model.MaMonHoc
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
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblChuDe>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string CHU_DE_ID = nameof(tblChuDe.ChuDeId);
        const string NOI_DUNG = nameof(tblChuDe.NoiDung);
        const string TEN_CHU_DE = nameof(tblChuDe.TenChuDe);
        const string MA_TRUONG = nameof(tblChuDe.MaTruong);
        const string MA_MON_HOC = nameof(tblChuDe.MaMonHoc);

        private void PopulateViewModel(APIQTChuDeViewModel viewModel, IDictionary values)
        {
            if (values.Contains(CHU_DE_ID))
            {
                viewModel.ChuDeId = Convert.ToInt32(values[CHU_DE_ID]);
            }
            if (values.Contains(NOI_DUNG))
            {
                viewModel.NoiDung = Convert.ToString(values[NOI_DUNG]);
            }
            if (values.Contains(TEN_CHU_DE))
            {
                viewModel.TenChuDe = Convert.ToString(values[TEN_CHU_DE]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
            if (values.Contains(MA_MON_HOC))
            {
                viewModel.MaMonHoc = Convert.ToString(values[MA_MON_HOC]);
            }
        }

        private void CopyToModel(APIQTChuDeViewModel viewModel, tblChuDe model)
        {
            model.ChuDeId = viewModel.ChuDeId;
            model.NoiDung = viewModel.NoiDung;
            model.TenChuDe = viewModel.TenChuDe;
            model.MaTruong = viewModel.MaTruong;
            model.MaMonHoc = viewModel.MaMonHoc;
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
