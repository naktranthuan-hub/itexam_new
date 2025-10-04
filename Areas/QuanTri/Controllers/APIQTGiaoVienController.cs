using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.ModelBinding;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    // If you need to use Data Annotation attributes, attach them to this view model instead of an XPO data model.
    public class APIQTGiaoVienViewModel
    {
        [Required(ErrorMessage = "Không được bỏ trống tên tài khoản")]
        public string TenTaiKhoan { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống tên hiển thị")]
        public string TenHienThi { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống mật khẩu")]
        public string MatKhau { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống loại tài khoản")]
        public string RoleType { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống email")]
        public string Email { get; set; }
        public string MaTruong { get; set; }
        public bool WrongPass { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống môn giảng dạy của giáo viên")]
        public string MonHoc { get; set; }
    }
    public class APIQTPhanCong
    {
        public string TenTaiKhoan { get; set; }
        public string TenHienThi { get; set; }
        public string[] LopDay { get; set; }
    }

    [Route("api/APIQTGiaoVien/{action}", Name = "APIQTGiaoVienApi")]
    public class APIQTGiaoVienController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public async Task<HttpResponseMessage> GetPhanCong(DataSourceLoadOptions loadOptions, string matruong)
        {
            var phancong = _uow.Query<tblTaiKhoanGV>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower()).Select(x => new APIQTPhanCong
            {
                TenTaiKhoan = x.TenTaiKhoan,
                TenHienThi = x.TenHienThi,
                LopDay = x.tblLops.Select(l => l.TenLop).ToArray()
            });
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(phancong, loadOptions));
        }
        [HttpPut]
        public async Task<HttpResponseMessage> UpdatePhanCong(FormDataCollection form)
        {

            var key = Convert.ToString(form.Get("key"));
            var model = await _uow.GetObjectByKeyAsync<tblTaiKhoanGV>(key, true);

            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            List<string> oldClass = model.tblLops.Select(x => x.TenLop).ToList();
            var keys = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            List<string> newClass = ((JArray)keys["LopDay"]).Select(x => x.ToString()).ToList();
            //Danh sách lớp bị mất sau khi chọn lại
            List<string> biMat = oldClass.Except(newClass).ToList();
            //Danh sách lớp được thêm vào sau khi chọn lại
            List<string> themVao = newClass.Except(oldClass).ToList();

            string strSQL = "", malop = "";
            if (biMat.Count > 0)
            {
                foreach (string s in biMat)
                {
                    malop += "'" + s.Trim() + "',";
                }
                malop = malop.Left(malop.Length - 1);
                strSQL += $"UPDATE tblLop SET TenTaiKhoan= CAST(NULL as nvarchar(50)) WHERE TenLop in ({malop});";
                await _uow.ExecuteNonQueryAsync(strSQL);
            }
            if (themVao.Count() > 0)
            {
                //Trước khi thêm vào kiểm tra những lớp không thể thêm vào
                List<string> lopDaPhanCong = _uow.Query<tblLop>().Where(x => x.TenTaiKhoan.TenTaiKhoan != key)
                                                                 .Select(x => x.TenLop).ToList();
                List<string> trungLop = themVao.Where(x => lopDaPhanCong.Contains(x)).ToList();

                themVao = themVao.Except(lopDaPhanCong).ToList();

                List<string> themVaoEdit = themVao.Select(x => x = "'" + x + "'").ToList();
                if (themVao.Count() > 0)
                {
                    strSQL = "";
                    strSQL += $"UPDATE tblLop SET TenTaiKhoan= '{key}'" +
                        $" WHERE TenLop in ({string.Join(", ", themVaoEdit)});";
                    await _uow.ExecuteNonQueryAsync(strSQL);
                }

                //if (trungLop.Count() > 0)
                //{
                //    //alertControl.Show(this, "Không thể phân công trùng lớp", $"Các lớp sau: {string.Join(", ", trungLop)} đã bị phân công trùng");
                //    //e.NewValue = string.Join(", ", newVal.Except(trungLop).Union(themVao));
                //    return Request.CreateResponse(HttpStatusCode.Conflict,$"Các lớp bị trùng: {string.Join(", ",trungLop)}");
                //}
            }
            return Request.CreateResponse(HttpStatusCode.OK);
        }
        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions, string matruong)
        {
            var tbltaikhoangvs = _uow.Query<tblTaiKhoanGV>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong.ToLower()).Select(i => new APIQTGiaoVienViewModel
            {
                TenTaiKhoan = i.TenTaiKhoan,
                TenHienThi = i.TenHienThi,
                MatKhau = i.MatKhau,
                RoleType = i.RoleType,
                Email = i.Email,
                MaTruong = i.MaTruong.MaTruong,
                MonHoc = i.MaMonHoc,
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "TenTaiKhoan" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbltaikhoangvs, loadOptions));
        }

        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblTaiKhoanGV(_uow);
            var viewModel = new APIQTGiaoVienViewModel();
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

            return Request.CreateResponse(HttpStatusCode.Created, new { model.TenTaiKhoan });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToString(form.Get("key"));
            var model = _uow.GetObjectByKey<tblTaiKhoanGV>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            string tenTaiKhoanRequest = HttpContext.Current.Request.Headers["tenTaikhoan"];
            if (model.TenTaiKhoan != tenTaiKhoanRequest && model.RoleType != "totruong")
            {
                return Request.CreateResponse(HttpStatusCode.Conflict, "Không thể sửa thông tin người khác");
            }
            var viewModel = new APIQTGiaoVienViewModel
            {
                TenTaiKhoan = model.TenTaiKhoan,
                TenHienThi = model.TenHienThi,
                MatKhau = model.MatKhau,
                RoleType = model.RoleType,
                Email = model.Email,
                MaTruong = model.MaTruong?.MaTruong,
                MonHoc = model.MaMonHoc,
            };

            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            await CopyToModelAsync(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.OK, "Đã cập nhật!");
        }

        [HttpDelete]
        public async Task Delete(FormDataCollection form)
        {
            var key = Convert.ToString(form.Get("key"));
            var model = _uow.GetObjectByKey<tblTaiKhoanGV>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        [HttpGet]
        public async Task<HttpResponseMessage> tblDSTruongTHCSLookup(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblDSTruongTHCS>()
                         orderby i.TenTruong
                         where i.Show == true
                         select new
                         {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> getRoletype(DataSourceLoadOptions loadOptions)
        {
            var lookup = from i in _uow.Query<tblRoleType>()
                             //where i.Show == true
                         select new
                         {
                             Value = i.MaLoai,
                             Text = i.TenLoai
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> getDsGiaoVien(DataSourceLoadOptions loadOptions, string matruong)
        {
            var lookup = from i in _uow.Query<tblTaiKhoanGV>()
                         orderby i.TenHienThi
                         where i.MaTruong.MaTruong == matruong
                         select new
                         {
                             Value = i.TenTaiKhoan,
                             Text = i.TenHienThi
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string TEN_TAI_KHOAN = nameof(tblTaiKhoanGV.TenTaiKhoan);
        const string TEN_HIEN_THI = nameof(tblTaiKhoanGV.TenHienThi);
        const string MAT_KHAU = nameof(tblTaiKhoanGV.MatKhau);
        const string ROLE_TYPE = nameof(tblTaiKhoanGV.RoleType);
        const string EMAIL = nameof(tblTaiKhoanGV.Email);
        const string MA_TRUONG = nameof(tblTaiKhoanGV.MaTruong);
        const string MON_HOC = nameof(tblTaiKhoanGV.MaMonHoc);

        private void PopulateViewModel(APIQTGiaoVienViewModel viewModel, IDictionary values)
        {
            if (values.Contains(TEN_TAI_KHOAN))
            {
                viewModel.TenTaiKhoan = Convert.ToString(values[TEN_TAI_KHOAN]);
            }
            if (values.Contains(TEN_HIEN_THI))
            {
                viewModel.TenHienThi = Convert.ToString(values[TEN_HIEN_THI]);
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
            if (values.Contains(MA_TRUONG))
            {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
            if (values.Contains("MonHoc"))
            {
                viewModel.MonHoc = Convert.ToString(values["MonHoc"]);
            }
        }

        private async Task CopyToModelAsync(APIQTGiaoVienViewModel viewModel, tblTaiKhoanGV model)
        {
            model.TenTaiKhoan = viewModel.TenTaiKhoan;
            model.TenHienThi = viewModel.TenHienThi;
            model.MatKhau = model.MatKhau == viewModel.MatKhau ? viewModel.MatKhau : viewModel.MatKhau.Encrypt();
            model.RoleType = viewModel.RoleType;
            model.Email = viewModel.Email;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(viewModel.MaTruong);
            model.MaMonHoc = viewModel.MonHoc;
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
