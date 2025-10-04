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
    public class CD_tblTaiKhoanViewModel
    {
        public int IdTaiKhoan { get; set; }
        [Required(ErrorMessage = "Tài khoản bắt buộc nhập")]
        public string TaiKhoan { get; set; }
        [Required(ErrorMessage = "Mật khẩu bắt buộc nhập")]
        public string MatKhau { get; set; }
        [Required(ErrorMessage = "Nhập lại bắt buộc nhập")]
        public string NhapLaiMatKhau { get; set; }
        [Required(ErrorMessage = "Số điện thoại bắt buộc nhập")]
        public string SoDienThoai { get; set; }

        public string Email { get; set; }
        [Required(ErrorMessage = "Họ tên bắt buộc nhập")]
        public string HoTen { get; set; }
        [Required(ErrorMessage = "Đơn vị bắt buộc nhập")]
        public string DonVi { get; set; }
    }

    [Route("api/CD_tblTaiKhoan/{action}", Name = "CD_tblTaiKhoanApi")]
    public class BTG_tblTaiKhoanController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions)
        {
            var cd_tbltaikhoan = _uow.Query<CD_tblTaiKhoan>().Select(i => new CD_tblTaiKhoanViewModel
            {
                IdTaiKhoan = i.IdTaiKhoan,
                TaiKhoan = i.TaiKhoan,
                MatKhau = i.MatKhau,
                SoDienThoai = i.SoDienThoai,
                Email = i.Email
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "IdTaiKhoan" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(cd_tbltaikhoan, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new CD_tblTaiKhoan(_uow);
            var viewModel = new CD_tblTaiKhoanViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.IdTaiKhoan });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<CD_tblTaiKhoan>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new CD_tblTaiKhoanViewModel
            {
                IdTaiKhoan = model.IdTaiKhoan,
                TaiKhoan = model.TaiKhoan,
                MatKhau = model.MatKhau,
                SoDienThoai = model.SoDienThoai,
                Email = model.Email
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
            var model = _uow.GetObjectByKey<CD_tblTaiKhoan>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string ID_TAI_KHOAN = nameof(CD_tblTaiKhoan.IdTaiKhoan);
        const string TAI_KHOAN = nameof(CD_tblTaiKhoan.TaiKhoan);
        const string MAT_KHAU = nameof(CD_tblTaiKhoan.MatKhau);
        const string SO_DIEN_THOAI = nameof(CD_tblTaiKhoan.SoDienThoai);
        const string EMAIL = nameof(CD_tblTaiKhoan.Email);

        private void PopulateViewModel(CD_tblTaiKhoanViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID_TAI_KHOAN))
            {
                viewModel.IdTaiKhoan = Convert.ToInt32(values[ID_TAI_KHOAN]);
            }
            if (values.Contains(TAI_KHOAN))
            {
                viewModel.TaiKhoan = Convert.ToString(values[TAI_KHOAN]);
            }
            if (values.Contains(MAT_KHAU))
            {
                viewModel.MatKhau = Convert.ToString(values[MAT_KHAU]);
            }
            if (values.Contains(SO_DIEN_THOAI))
            {
                viewModel.SoDienThoai = Convert.ToString(values[SO_DIEN_THOAI]);
            }
            if (values.Contains(EMAIL))
            {
                viewModel.Email = Convert.ToString(values[EMAIL]);
            }
        }

        private void CopyToModel(CD_tblTaiKhoanViewModel viewModel, CD_tblTaiKhoan model)
        {
            model.IdTaiKhoan = viewModel.IdTaiKhoan;
            model.TaiKhoan = viewModel.TaiKhoan;
            model.MatKhau = viewModel.MatKhau;
            model.SoDienThoai = viewModel.SoDienThoai;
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
