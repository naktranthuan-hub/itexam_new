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
    public class CD_tblCauHoiViewModel
    {
        public int IdCauHoi { get; set; }
        public string NoiDung { get; set; }
        public string TraLoi1 { get; set; }
        public string TraLoi2 { get; set; }
        public string TraLoi3 { get; set; }
        public string TraLoi4 { get; set; }
        public string DapAn { get; set; }
        public int IdChiTiet { get; set; }
        public Int64 STT { get; set; }
    }

    [Route("api/CD_CauHoi/{action}", Name = "CD_tblCauHoiApi")]
    public class BTG_tblCauHoiController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var cd_tblcauhoi = _uow.Query<CD_tblCauHoi>().Select(i => new CD_tblCauHoiViewModel
            {
                IdCauHoi = i.IdCauHoi,
                NoiDung = i.NoiDung,
                TraLoi1 = i.TraLoi1,
                TraLoi2 = i.TraLoi2,
                TraLoi3 = i.TraLoi3,
                TraLoi4 = i.TraLoi4,
                DapAn = i.DapAn
            });
            loadOptions.Take = 3;

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "IdCauHoi" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(cd_tblcauhoi, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new CD_tblCauHoi(_uow);
            var viewModel = new CD_tblCauHoiViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.IdCauHoi });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<CD_tblCauHoi>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new CD_tblCauHoiViewModel
            {
                IdCauHoi = model.IdCauHoi,
                NoiDung = model.NoiDung,
                TraLoi1 = model.TraLoi1,
                TraLoi2 = model.TraLoi2,
                TraLoi3 = model.TraLoi3,
                TraLoi4 = model.TraLoi4,
                DapAn = model.DapAn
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
            var model = _uow.GetObjectByKey<CD_tblCauHoi>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string ID_CAU_HOI = nameof(CD_tblCauHoi.IdCauHoi);
        const string NOI_DUNG = nameof(CD_tblCauHoi.NoiDung);
        const string TRA_LOI1 = nameof(CD_tblCauHoi.TraLoi1);
        const string TRA_LOI2 = nameof(CD_tblCauHoi.TraLoi2);
        const string TRA_LOI3 = nameof(CD_tblCauHoi.TraLoi3);
        const string TRA_LOI4 = nameof(CD_tblCauHoi.TraLoi4);
        const string DAP_AN = nameof(CD_tblCauHoi.DapAn);

        private void PopulateViewModel(CD_tblCauHoiViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID_CAU_HOI))
            {
                viewModel.IdCauHoi = Convert.ToInt32(values[ID_CAU_HOI]);
            }
            if (values.Contains(NOI_DUNG))
            {
                viewModel.NoiDung = Convert.ToString(values[NOI_DUNG]);
            }
            if (values.Contains(TRA_LOI1))
            {
                viewModel.TraLoi1 = Convert.ToString(values[TRA_LOI1]);
            }
            if (values.Contains(TRA_LOI2))
            {
                viewModel.TraLoi2 = Convert.ToString(values[TRA_LOI2]);
            }
            if (values.Contains(TRA_LOI3))
            {
                viewModel.TraLoi3 = Convert.ToString(values[TRA_LOI3]);
            }
            if (values.Contains(TRA_LOI4))
            {
                viewModel.TraLoi4 = Convert.ToString(values[TRA_LOI4]);
            }
            if (values.Contains(DAP_AN))
            {
                viewModel.DapAn = Convert.ToString(values[DAP_AN]);
            }
        }

        private void CopyToModel(CD_tblCauHoiViewModel viewModel, CD_tblCauHoi model)
        {
            model.IdCauHoi = viewModel.IdCauHoi;
            model.NoiDung = viewModel.NoiDung;
            model.TraLoi1 = viewModel.TraLoi1;
            model.TraLoi2 = viewModel.TraLoi2;
            model.TraLoi3 = viewModel.TraLoi3;
            model.TraLoi4 = viewModel.TraLoi4;
            model.DapAn = viewModel.DapAn;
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
