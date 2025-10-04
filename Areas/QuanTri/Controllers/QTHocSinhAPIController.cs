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
    public class QTHocSinhViewModel
    {
        public int Id { get; set; }
        public int STTTrongLop { get; set; }
        public string HoTen { get; set; }
        public string Lop { get; set; }
        public bool DaDangNhap { get; set; }
        public bool DaKiemTra { get; set; }
        public string MaTruong { get; set; }
        public string MatKhau { get; set; }
        public string RoleType { get; set; }
        public string Email { get; set; }
    }

    [Route("api/QTHocSinhAPI/{action}", Name = "QTHocSinhAPI")]
    public class QTHocSinhAPIController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();



        [HttpGet]
        public async Task<HttpResponseMessage> Get(string tentaikhoan, string matruong, DataSourceLoadOptions loadOptions)
        {
            List<string> tblLops = _uow.Query<tblLop>().Where(x => x.TenTaiKhoan.TenTaiKhoan == tentaikhoan).Select(i => i.TenLop).ToList();
            var hocsinh = _uow.Query<tblHocSinh>().Select(i => new QTHocSinhViewModel
            {
                Id = i.Id,
                STTTrongLop = i.STTTrongLop,
                HoTen = i.HoTen,
                Lop = i.Lop,
                DaDangNhap = i.DaDangNhap,
                DaKiemTra = i.DaKiemTra,
                MaTruong = i.MaTruong.MaTruong,
                MatKhau = i.MatKhau,
                RoleType = i.RoleType,
                Email = i.Email
            }).Where(x => x.MaTruong == matruong && tblLops.Contains(x.Lop)).Select(x => x);
            //var tblhocsinhs = _uow.Query<tblHocSinh>().Where(x=>x.MaTruong.MaTruong==matruong).Select(i => new QTHocSinhViewModel {
            //    Id = i.Id,
            //    STTTrongLop = i.STTTrongLop,
            //    HoTen = i.HoTen,
            //    Lop = i.Lop,
            //    DaDangNhap = i.DaDangNhap,
            //    DaKiemTra = i.DaKiemTra,
            //    MaTruong = i.MaTruong.MaTruong,
            //    MatKhau = i.MatKhau,
            //    RoleType = i.RoleType,
            //    Email = i.Email
            //});
            //.Any(x => tblLops.Contains(x.Lop))
            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "Id" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(hocsinh, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblHocSinh(_uow);
            var viewModel = new QTHocSinhViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            viewModel.RoleType = "hs";
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);
            try
            {
                await _uow.CommitChangesAsync();
            }
            catch (Exception ex)
            {
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, ex.Message);
            }

            return Request.CreateResponse(HttpStatusCode.Created, new { model.Id });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblHocSinh>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new QTHocSinhViewModel
            {
                Id = model.Id,
                STTTrongLop = model.STTTrongLop,
                HoTen = model.HoTen,
                Lop = model.Lop,
                DaDangNhap = model.DaDangNhap,
                DaKiemTra = model.DaKiemTra,
                MaTruong = model.MaTruong?.MaTruong,
                MatKhau = model.MatKhau,
                RoleType = model.RoleType,
                Email = model.Email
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
                         orderby i.TenTruong
                         select new
                         {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> dsLop(DataSourceLoadOptions loadOptions, string matruong)
        {
            var lookup = from i in _uow.Query<tblLop>()
                         orderby i.MaLop
                         where i.MaTruong.MaTruong.ToLower() == matruong
                         select new { Value = i.TenLop, Text = i.TenLop };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string ID = nameof(tblHocSinh.Id);
        const string STTTRONG_LOP = nameof(tblHocSinh.STTTrongLop);
        const string HO_TEN = nameof(tblHocSinh.HoTen);
        const string LOP = nameof(tblHocSinh.Lop);
        const string DA_DANG_NHAP = nameof(tblHocSinh.DaDangNhap);
        const string DA_KIEM_TRA = nameof(tblHocSinh.DaKiemTra);
        const string MA_TRUONG = nameof(tblHocSinh.MaTruong);
        const string MAT_KHAU = nameof(tblHocSinh.MatKhau);
        const string ROLE_TYPE = nameof(tblHocSinh.RoleType);
        const string EMAIL = nameof(tblHocSinh.Email);

        private void PopulateViewModel(QTHocSinhViewModel viewModel, IDictionary values)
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
            if (values.Contains(DA_DANG_NHAP))
            {
                viewModel.DaDangNhap = values[DA_DANG_NHAP].Equals(true);
                //viewModel.DaDangNhap = Convert.ToBoolean(values[DA_DANG_NHAP]);
            }
            if (values.Contains(DA_KIEM_TRA))
            {
                viewModel.DaKiemTra = Convert.ToBoolean(values[DA_KIEM_TRA]);
            }
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
            if (values.Contains(MAT_KHAU))
            {
                viewModel.MatKhau = Convert.ToString(values[MAT_KHAU]);
            }
            if (values.Contains(ROLE_TYPE))
            {
                viewModel.RoleType = Convert.ToString(values[ROLE_TYPE]);
            }
            if (values.Contains(EMAIL))
            {
                viewModel.Email = Convert.ToString(values[EMAIL]);
            }
        }

        private async Task CopyToModelAsync(QTHocSinhViewModel viewModel, tblHocSinh model)
        {
            System.Web.HttpCookie user = System.Web.HttpContext.Current.Request.Cookies["User"];
            string matruong = user.Values["MaTruong"];
            model.Id = viewModel.Id;
            model.STTTrongLop = viewModel.STTTrongLop;
            model.HoTen = viewModel.HoTen;
            model.Lop = viewModel.Lop;
            model.DaDangNhap = viewModel.DaDangNhap;
            model.DaKiemTra = viewModel.DaKiemTra;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(matruong);
            model.MatKhau = viewModel.MatKhau;
            model.RoleType = viewModel.RoleType;
            model.Email = viewModel.Email;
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
