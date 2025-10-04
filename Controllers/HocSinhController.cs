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
    public class HocSinhViewModel
    {
        public int Id { get; set; }
        public int STTTrongLop { get; set; }
        public string HoTen { get; set; }
        public string Lop { get; set; }
        public bool SaiMatKhau { get; set; }
        public string MaTruong { get; set; }
        public string MatKhau { get; set; }
        public int Khoi { get; set; }
        public long GamePoint { get; set; }
        /// <summary>
        /// AutoPoupLogin<br/>
        ///     <b>true</b>: Popup login sẽ tự động hiển thị (dùng khi hiển thị popup đăng nhập được gọi khi hết session)<br/>
        ///     <b>false</b>: không hiển thị tự động
        /// </summary>
        public bool AutoPoupLogin { get; set; }
    }
    public class KhoiLop
    {
        public int Value { get; set; }
        public string Text { get; set; }
    }

    [Route("api/HocSinh/{action}", Name = "HocSinhApi")]
    public class HocSinhController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var tblhocsinhs = _uow.Query<tblHocSinh>().Select(i => new HocSinhViewModel
            {
                Id = i.Id,
                STTTrongLop = i.STTTrongLop,
                HoTen = i.HoTen,
                Lop = i.Lop,
                MaTruong = i.MaTruong.MaTruong,
                MatKhau = i.MatKhau,
                GamePoint = i.GamePoint,
            });

            // If you work with a large amount of data, consider specifying the PaginateViaPrimaryKey and PrimaryKey properties.
            // In this case, keys and data are loaded in separate queries. This can make the SQL execution plan more efficient.
            // Refer to the topic https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "Id" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblhocsinhs, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblHocSinh(_uow);
            var viewModel = new HocSinhViewModel();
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
            var model = _uow.GetObjectByKey<tblHocSinh>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new HocSinhViewModel
            {
                Id = model.Id,
                STTTrongLop = model.STTTrongLop,
                HoTen = model.HoTen,
                Lop = model.Lop,
                MaTruong = model.MaTruong?.MaTruong,
                MatKhau = model.MatKhau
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
            var model = _uow.GetObjectByKey<tblHocSinh>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblDSTruongTHCSLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblDSTruongTHCS>()
                         where i.Show == true
                         orderby i.TenTruong
                         select new
                         {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> GetLopByTruongKhoi(string Khoi, string MaTruong, DataSourceLoadOptions loadOptions)
        {
            var result = _uow.Query<tblLop>().OrderBy(x => x.TenLop)
                        .Where(x => x.MaTruong.MaTruong == MaTruong && x.Khoi.ToString() == Khoi)
                        .Select(x => new { Value = x.TenLop, Text = x.TenLop });
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(result, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetLopByTruongKhoiv2(string Khoi, string MaTruong, DataSourceLoadOptions loadOptions)
        {
            var result = _uow.Query<tblHocSinh>().OrderBy(x => x.Id)
                        .Where(x => x.MaTruong.MaTruong == MaTruong && x.Lop.StartsWith(Khoi))
                        .Select(x => new { Value = x.Lop, Text = x.Lop });
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(result, loadOptions));
        }


        [HttpGet]
        public async Task<HttpResponseMessage> GetKhoiByTruong(string MaTruong, DataSourceLoadOptions loadOptions)
        {
            var result = _uow.Query<tblLop>().OrderBy(x => x.Khoi)
                        .Where(x => x.MaTruong.MaTruong == MaTruong)
                        .Select(x => new { Value = x.Khoi, Text = "Khối " + x.Khoi });
            //loadOptions.Group = new GroupingInfo[] { new GroupingInfo() { Selector = "Value" } };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(result, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> GetHocSinhByTruongLop(string MaTruong, string Lop, DataSourceLoadOptions loadOptions)
        {
            try
            {
                var lookup = from i in _uow.Query<tblHocSinh>()
                             orderby i.STTTrongLop
                             where i.MaTruong.MaTruong == MaTruong && i.Lop == Lop && i.DaDangNhap == true
                             select new
                             {
                                 Value = i.HoTen,
                                 Text = string.Format("{0:00}", i.STTTrongLop) + "-" + i.HoTen
                             };
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
            }
            catch
            {
                return null;
            }
        }

        const string ID = nameof(tblHocSinh.Id);
        const string STTTRONG_LOP = nameof(tblHocSinh.STTTrongLop);
        const string HO_TEN = nameof(tblHocSinh.HoTen);
        const string LOP = nameof(tblHocSinh.Lop);
        const string DA_DANG_NHAP = nameof(tblHocSinh.DaDangNhap);
        const string DA_KIEM_TRA = nameof(tblHocSinh.DaKiemTra);
        const string MA_TRUONG = nameof(tblHocSinh.MaTruong);
        const string MAT_KHAU = nameof(tblHocSinh.MatKhau);

        private void PopulateViewModel(HocSinhViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID))
            {
                viewModel.Id = Convert.ToInt32(values[ID]);
            }
            if (values.Contains(STTTRONG_LOP))
            {
                viewModel.STTTrongLop = Convert.ToInt32(values[STTTRONG_LOP]);
            }
            if (values.Contains(HO_TEN))
            {
                viewModel.HoTen = Convert.ToString(values[HO_TEN]);
            }
            if (values.Contains(LOP))
            {
                viewModel.Lop = Convert.ToString(values[LOP]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
            if (values.Contains(MAT_KHAU))
            {
                viewModel.MatKhau = Convert.ToString(values[MAT_KHAU]);
            }
        }

        private async Task CopyToModelAsync(HocSinhViewModel viewModel, tblHocSinh model)
        {
            model.Id = viewModel.Id;
            model.STTTrongLop = viewModel.STTTrongLop;
            model.HoTen = viewModel.HoTen;
            model.Lop = viewModel.Lop;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(viewModel.MaTruong);
            model.MatKhau = viewModel.MatKhau;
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
