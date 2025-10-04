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
    public class APIQTBaiHocViewModel
    {
        public int BaiHocId { get; set; }
        public string TieuDe { get; set; }
        public string NoiDung { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime ModifyTime { get; set; }
        public bool Show { get; set; }
        public string Tags { get; set; }
        public string ChuDe { get; set; }
        public string Owner { get; set; }
        public string TieuDeImage { get; set; }
        public int Views { get; set; }
        public int Khoi { get; set; }

    }

    [Route("api/APIQTBaiHoc/{action}", Name = "APIQTBaiHocApi")]
    public class APIQTBaiHocController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(string matruong, DataSourceLoadOptions loadOptions)
        {
            var tblbaihocs = _uow.Query<tblBaiHoc>().Where(x => x.Owner.Contains(matruong)).Select(i => new APIQTBaiHocViewModel
            {
                BaiHocId = i.BaiHocId,
                TieuDe = i.TieuDe,
                NoiDung = i.NoiDung,
                CreateTime = i.CreateTime,
                ModifyTime = i.ModifyTime,
                Show = i.Show,
                Tags = i.Tags,
                ChuDe = i.ChuDeId.TenChuDe,
                Owner = i.Owner,
                TieuDeImage = i.TieuDeImage,
                Views = i.Views,
                Khoi = i.KhoiId.Khoi,
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            loadOptions.PrimaryKey = new[] { "BaiHocId" };
            loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblbaihocs, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblBaiHoc(_uow);
            var viewModel = new APIQTBaiHocViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.BaiHocId });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblBaiHoc>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTBaiHocViewModel
            {
                BaiHocId = model.BaiHocId,
                TieuDe = model.TieuDe,
                NoiDung = model.NoiDung,
                CreateTime = model.CreateTime,
                ModifyTime = model.ModifyTime,
                Show = model.Show,
                Tags = model.Tags,
                ChuDe = model.ChuDeId.NoiDung,
                Owner = model.Owner,
                TieuDeImage = model.TieuDeImage,
                Views = model.Views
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
            var model = _uow.GetObjectByKey<tblBaiHoc>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string BAI_HOC_ID = nameof(tblBaiHoc.BaiHocId);
        const string TIEU_DE = nameof(tblBaiHoc.TieuDe);
        const string NOI_DUNG = nameof(tblBaiHoc.NoiDung);
        const string CREATE_TIME = nameof(tblBaiHoc.CreateTime);
        const string MODIFY_TIME = nameof(tblBaiHoc.ModifyTime);
        const string SHOW = nameof(tblBaiHoc.Show);
        const string TAGS = nameof(tblBaiHoc.Tags);
        const string CHU_DE = nameof(tblBaiHoc.ChuDeId);
        const string OWNER = nameof(tblBaiHoc.Owner);
        const string TIEU_DE_IMAGE = nameof(tblBaiHoc.TieuDeImage);
        const string VIEWS = nameof(tblBaiHoc.Views);

        private void PopulateViewModel(APIQTBaiHocViewModel viewModel, IDictionary values)
        {
            if (values.Contains(BAI_HOC_ID))
            {
                viewModel.BaiHocId = Convert.ToInt32(values[BAI_HOC_ID]);
            }
            if (values.Contains(TIEU_DE))
            {
                viewModel.TieuDe = Convert.ToString(values[TIEU_DE]);
            }
            if (values.Contains(NOI_DUNG))
            {
                viewModel.NoiDung = Convert.ToString(values[NOI_DUNG]);
            }
            if (values.Contains(CREATE_TIME))
            {
                viewModel.CreateTime = Convert.ToDateTime(values[CREATE_TIME]);
            }
            if (values.Contains(MODIFY_TIME))
            {
                viewModel.ModifyTime = Convert.ToDateTime(values[MODIFY_TIME]);
            }
            if (values.Contains(SHOW))
            {
                viewModel.Show = Convert.ToBoolean(values[SHOW]);
            }
            if (values.Contains(TAGS))
            {
                viewModel.Tags = Convert.ToString(values[TAGS]);
            }
            if (values.Contains(CHU_DE))
            {
                viewModel.ChuDe = Convert.ToString(values[CHU_DE]);
            }
            if (values.Contains(OWNER))
            {
                viewModel.Owner = Convert.ToString(values[OWNER]);
            }
            if (values.Contains(TIEU_DE_IMAGE))
            {
                viewModel.TieuDeImage = Convert.ToString(values[TIEU_DE_IMAGE]);
            }
            if (values.Contains(VIEWS))
            {
                viewModel.Views = Convert.ToInt32(values[VIEWS]);
            }
        }

        private void CopyToModel(APIQTBaiHocViewModel viewModel, tblBaiHoc model)
        {
            model.BaiHocId = viewModel.BaiHocId;
            model.TieuDe = viewModel.TieuDe;
            model.NoiDung = viewModel.NoiDung;
            model.CreateTime = viewModel.CreateTime;
            model.ModifyTime = viewModel.ModifyTime;
            model.Show = viewModel.Show;
            model.Tags = viewModel.Tags;
            model.ChuDeId.NoiDung = viewModel.ChuDe;
            model.Owner = viewModel.Owner;
            model.TieuDeImage = viewModel.TieuDeImage;
            model.Views = viewModel.Views;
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
