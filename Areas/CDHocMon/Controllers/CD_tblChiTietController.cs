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
    public class CD_tblChiTietViewModel
    {
        public int IdChiTiet { get; set; }
        public int? IdDiem { get; set; }
        public int? IdCauHoi { get; set; }
        public string LuaChon { get; set; }
        public bool Dung { get; set; }
    }

    [Route("api/CD_tblChiTiet/{action}", Name = "CD_tblChiTietApi")]
    public class BTG_tblChiTietController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var cd_tblchitiet = _uow.Query<CD_tblChiTiet>().Select(i => new CD_tblChiTietViewModel
            {
                IdChiTiet = i.IdChiTiet,
                IdDiem = i.IdDiem.IdDiem,
                IdCauHoi = i.IdCauHoi.IdCauHoi,
                LuaChon = i.LuaChon,
                Dung = i.Dung
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "IdChiTiet" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(cd_tblchitiet, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new CD_tblChiTiet(_uow);
            var viewModel = new CD_tblChiTietViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.IdChiTiet });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<CD_tblChiTiet>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new CD_tblChiTietViewModel
            {
                IdChiTiet = model.IdChiTiet,
                IdDiem = model.IdDiem?.IdDiem,
                IdCauHoi = model.IdCauHoi?.IdCauHoi,
                LuaChon = model.LuaChon,
                Dung = model.Dung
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
            var model = _uow.GetObjectByKey<CD_tblChiTiet>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> CD_tblDiemLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<CD_tblDiem>()
                         orderby i.IdTaiKhoan
                         select new
                         {
                             Value = i.IdDiem,
                             Text = i.IdTaiKhoan
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> CD_tblCauHoiLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<CD_tblCauHoi>()
                         orderby i.NoiDung
                         select new
                         {
                             Value = i.IdCauHoi,
                             Text = i.NoiDung
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string ID_CHI_TIET = nameof(CD_tblChiTiet.IdChiTiet);
        const string ID_DIEM = nameof(CD_tblChiTiet.IdDiem);
        const string ID_CAU_HOI = nameof(CD_tblChiTiet.IdCauHoi);
        const string LUA_CHON = nameof(CD_tblChiTiet.LuaChon);
        const string DUNG = nameof(CD_tblChiTiet.Dung);

        private void PopulateViewModel(CD_tblChiTietViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID_CHI_TIET))
            {
                viewModel.IdChiTiet = Convert.ToInt32(values[ID_CHI_TIET]);
            }
            if (values.Contains(ID_DIEM))
            {
                viewModel.IdDiem = values[ID_DIEM] != null ? Convert.ToInt32(values[ID_DIEM]) : (int?)null;
            }
            if (values.Contains(ID_CAU_HOI))
            {
                viewModel.IdCauHoi = values[ID_CAU_HOI] != null ? Convert.ToInt32(values[ID_CAU_HOI]) : (int?)null;
            }
            if (values.Contains(LUA_CHON))
            {
                viewModel.LuaChon = Convert.ToString(values[LUA_CHON]);
            }
            if (values.Contains(DUNG))
            {
                viewModel.Dung = Convert.ToBoolean(values[DUNG]);
            }
        }

        private async Task CopyToModelAsync(CD_tblChiTietViewModel viewModel, CD_tblChiTiet model)
        {
            model.IdChiTiet = viewModel.IdChiTiet;
            model.IdDiem = await _uow.GetObjectByKeyAsync<CD_tblDiem>(viewModel.IdDiem);
            model.IdCauHoi = await _uow.GetObjectByKeyAsync<CD_tblCauHoi>(viewModel.IdCauHoi);
            model.LuaChon = viewModel.LuaChon;
            model.Dung = viewModel.Dung;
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
