using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
    public class APIQTBoCauHoiViewModel
    {
        public int Id { get; set; }
        public int? MaCauHoi { get; set; }
        public int? MaKyKT { get; set; }
    }
    public class DSMaCauHoi
    {
        public int Id { get; set; }
    }

    [Route("api/APIQTBoCauHoi/{action}", Name = "APIQTBoCauHoiApi")]
    public class APIQTBoCauHoiController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var tblbocauhois = _uow.Query<tblBoCauHoi>().Select(i => new APIQTBoCauHoiViewModel
            {
                Id = i.Id,
                MaCauHoi = i.MaCauHoi.Id,
                MaKyKT = i.MaKyKT.MaKyKT
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "Id" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblbocauhois, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblBoCauHoi(_uow);
            var viewModel = new APIQTBoCauHoiViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.Id });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblBoCauHoi>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTBoCauHoiViewModel
            {
                Id = model.Id,
                MaCauHoi = model.MaCauHoi?.Id,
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
            var model = _uow.GetObjectByKey<tblBoCauHoi>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblCauHoisLookup(DataSourceLoadOptions loadOptions)
        {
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
        [HttpGet]
        [ActionName("ThemNhieu")]
        public async Task<HttpResponseMessage> ThemNhieuCauHoiVaoBoCauHoi(string maKyKT, string maCauHois)
        {
            string strSQL = $"Select MaCauHoi as Id From tblBoCauHoi Where MaKyKT={maKyKT}";
            var IdsCauhoi = await _uow.ExecuteQueryWithMetadataAsync(strSQL);
            JArray jsonArray = JArray.Parse(IdsCauhoi.SelectDataToString());

            IEnumerable<string> lstMaCauHois = jsonArray.Select(x => x["Id"].ToString()).ToList();
            IEnumerable<string> _maCauHois = maCauHois.Split(',').ToList();//Biến lưu trữ các Id câu hỏi chưa được gán vào bộ câu hỏi tương ứng

            _maCauHois = _maCauHois.Except(lstMaCauHois).ToList();//Tiến hành lọc lại các mã câu hỏi chưa được gán vào bộ câu hỏi
            if (_maCauHois.Count() > 0)
            { //TODO: Thực hiện dòng lệnh thêm 1 loạt các Id câu hỏi vào bộ câu hỏi
                strSQL = "";
                strSQL = $"Insert into tblBoCauHoi(MaKyKT,MaCauHoi) Select {maKyKT}, Id From tblCauHoi Where Id in({string.Join(", ", _maCauHois)})";

                await _uow.ExecuteNonQueryAsync(strSQL);

                return Request.CreateResponse(HttpStatusCode.OK);
            }
            else
            {
                return Request.CreateResponse(HttpStatusCode.NotAcceptable, "Các câu hỏi đã có trong kỳ kiểm tra đã chọn");
            }
        }
        [HttpGet]
        [ActionName("XoaNhieu")]
        public async Task<HttpResponseMessage> XoaNhieuCauHoiKhoiBoCauHoi(string maKyKT, string maCauHois)
        {
            if (maCauHois.Length > 0)
            { //TODO: Thực hiện dòng lệnh thêm 1 loạt các Id câu hỏi vào bộ câu hỏi
                string strSQL = "";
                strSQL = $"Delete tblBoCauHoi Where MaKyKT =  {maKyKT} and MaCauHoi in({maCauHois})";

                await _uow.ExecuteNonQueryAsync(strSQL);

                return Request.CreateResponse(HttpStatusCode.OK);
            }
            else
            {
                return Request.CreateResponse(HttpStatusCode.NotAcceptable, "Các câu hỏi đã có trong kỳ kiểm tra đã chọn");
            }
        }
        const string ID = nameof(tblBoCauHoi.Id);
        const string MA_CAU_HOI = nameof(tblBoCauHoi.MaCauHoi);
        const string MA_KY_KT = nameof(tblBoCauHoi.MaKyKT);

        private void PopulateViewModel(APIQTBoCauHoiViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID))
            {
                viewModel.Id = Convert.ToInt32(values[ID]);
            }
            if (values.Contains(MA_CAU_HOI))
            {
                viewModel.MaCauHoi = values[MA_CAU_HOI] != null ? Convert.ToInt32(values[MA_CAU_HOI]) : (int?)null;
            }
            if (values.Contains(MA_KY_KT))
            {
                viewModel.MaKyKT = values[MA_KY_KT] != null ? Convert.ToInt32(values[MA_KY_KT]) : (int?)null;
            }
        }

        private async Task CopyToModelAsync(APIQTBoCauHoiViewModel viewModel, tblBoCauHoi model)
        {
            model.Id = viewModel.Id;
            model.MaCauHoi = await _uow.GetObjectByKeyAsync<tblCauHoi>(viewModel.MaCauHoi);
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
