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
    public class APIQTKyKTViewModel
    {
        public int MaKyKT { get; set; }
        public string TenKyKT { get; set; }
        public string[] KhoiLop { get; set; }
        public bool ChoPhepKT { get; set; }
        public string MatMa { get; set; }
        public short HeSo { get; set; }
        public short TongSoCauHoi { get; set; }
        public string MaTruong { get; set; }
        public int ThoiGianLamBai { get; set; }
        public bool TronTL { get; set; }
        public bool Show { get; set; }
        public string LuaChonPhanLoaiCauHoi { get; set; }
        public short OrderNo { get; set; }
        public string HocKy { get; set; }
        public string OnTap_KiemTra { get; set; }
        public bool HienThiDiem { get; set; }
    }
    public class Value_Text
    {
        public string Value { get; set; }
        public string Text { get; set; }
    }
    public class KyKTModel
    {
        public int Value { get; set; }
        public string Text { get; set; }
        public short OrderNo { get; set; }
        public string GroupHocKy { get; set; }
        public string GroupLoai { get; set; }
        public string Khoi { get; set; }
    }

    [Route("api/APIQTKyKT/{action}", Name = "APIQTKyKTApi")]
    public class APIQTKyKTController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        [HttpGet]
        public HttpResponseMessage Get(DataSourceLoadOptions loadOptions, string matruong)
        {
            loadOptions.PrimaryKey = new[] { "MaKyKT" };
            try
            {
                List<string> lops = JsonConvert.DeserializeObject<List<string>>(System.Web.HttpContext.Current.Request.Cookies["User"].Values["LopDay"]);
                List<APIQTKyKTViewModel> tblkykts = _uow.Query<tblKyKT>()
                        .Where(x => x.MaTruong.MaTruong.ToLower() == matruong && lops.Contains(x.KhoiLop))
                        .Select(i => new APIQTKyKTViewModel
                        {
                            MaKyKT = i.MaKyKT,
                            TenKyKT = i.TenKyKT,
                            KhoiLop = stringToStringArray(i.KhoiLop),
                            ChoPhepKT = i.ChoPhepKT,
                            MatMa = i.MatMa, //System.Web.HttpContext.Current.Request.Cookies["User"].Values["RoleType"] == "totruong"?i.MatMa:"****",
                            HeSo = i.HeSo,
                            TongSoCauHoi = i.TongSoCauHoi,
                            MaTruong = i.MaTruong.MaTruong,
                            ThoiGianLamBai = i.ThoiGianLamBai,
                            TronTL = i.TronTL,
                            Show = i.Show,
                            LuaChonPhanLoaiCauHoi = i.LuaChonPhanLoaiCauHoi,
                            OrderNo = i.OrderNo,
                            HienThiDiem = i.HienThiDiem,
                        }).ToList();
                foreach (APIQTKyKTViewModel item in tblkykts)
                {
                    item.HocKy = item.TenKyKT.Left(4).Trim();
                    item.OnTap_KiemTra = (item.TenKyKT.IndexOf("Ôn tập") > 0 || item.TenKyKT.IndexOf("ôn tập") > 0) ? "Ôn tập" : "Kiểm tra";
                }
                // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
                // This can make SQL execution plans more efficient.
                // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
                // loadOptions.PrimaryKey = new[] { "MaKyKT" };
                // loadOptions.PaginateViaPrimaryKey = true;

                return Request.CreateResponse(DataSourceLoader.Load(tblkykts, loadOptions));
            }
            catch (Exception e)
            {
                return Request.CreateResponse(e.Message);
            }
        }
        private string[] stringToStringArray(string s)
        {
            if (s == null) return new string[1];
            string[] sA = s.Split(',');
            return sA.ToArray();
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetForCauHoiWithGroup(DataSourceLoadOptions loadOptions, string matruong)
        {
            loadOptions.PrimaryKey = new[] { "Value" };
            var tblkykts = _uow.Query<tblKyKT>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong).Select(i => new KyKTModel
            {
                Value = i.MaKyKT,
                Text = i.TenKyKT,
                OrderNo = i.OrderNo,
                GroupHocKy = i.TenKyKT.IndexOf("HKI") > 0 ? "HKI" : "HKII",
                GroupLoai = (i.TenKyKT.IndexOf("Ôn tập") > 0 || i.TenKyKT.IndexOf("ôn tập") > 0) ? "Ôn tập" : "Kiểm tra"
            });
            loadOptions.Sort = new[] { new SortingInfo() { Desc = false, Selector = "OrderNo" } };
            loadOptions.Group = new[] { new GroupingInfo() { Selector = "GroupLoai" } };
            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaKyKT" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblkykts, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetForCauHoi(DataSourceLoadOptions loadOptions, string matruong, string khoi = "")
        {
            return await GetForCauHoi(loadOptions, matruong, null, khoi);
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetForCauHoi(DataSourceLoadOptions loadOptions, string matruong, string tenTaiKhoan, string lop = "")
        {
            loadOptions.PrimaryKey = new[] { "Value" };
            loadOptions.Sort = new SortingInfo[] { new SortingInfo() { Selector = "OrderNo", Desc = false } };

            string khoi = (lop != "" && lop != null) ? lop.Left(1) : "";
            if (khoi == "")
            {
                //tblTaiKhoanGV taiKhoanGV = _uow.Query<tblTaiKhoanGV>().Where(x=>x.TenTaiKhoan==tenTaiKhoan).FirstOrDefault();
                //List<string> khois= taiKhoanGV.tblLops.Select(x => x.Khoi.ToString()).Distinct().ToList();
                List<string> khois = new List<string>();
                string role = "";
                if (tenTaiKhoan == null)
                    khois = new List<string>() { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12" };
                else
                {
                    khois = _uow.Query<tblLop>().Where(x => x.TenTaiKhoan.TenTaiKhoan == tenTaiKhoan).Select(x => x.Khoi.ToString()).Distinct().ToList();
                    role = _uow.Query<tblTaiKhoanGV>().Single(x => x.TenTaiKhoan == tenTaiKhoan).RoleType;
                }
                if (role == "bgh")
                {
                    khois = new List<string> { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12" };
                }
                var tblkykts = _uow.Query<tblKyKT>()
                    .Where(x => x.MaTruong.MaTruong.ToLower() == matruong && khois.Contains(x.KhoiLop))
                    .Select(i => new KyKTModel
                    {
                        Value = i.MaKyKT,
                        Khoi = i.KhoiLop,
                        Text = i.TenKyKT,
                        OrderNo = i.OrderNo,
                        GroupHocKy = i.TenKyKT.IndexOf("HKII") >= 0 ? "HKII" : "HKI",
                        GroupLoai = (i.TenKyKT.IndexOf("Ôn tập") > 0 || i.TenKyKT.IndexOf("ôn tập") > 0) ? "Ôn tập" : "Kiểm tra"
                    });
                if (role == "bgh")
                {
                    tblkykts = tblkykts.Where(x => x.GroupLoai != "Ôn tập");
                }
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblkykts, loadOptions));
            }
            else
            {
                string role = _uow.Query<tblTaiKhoanGV>().Single(x => x.TenTaiKhoan == tenTaiKhoan).RoleType;
                var tblkykts = _uow.Query<tblKyKT>().Where(x => x.MaTruong.MaTruong.ToLower() == matruong && x.KhoiLop == khoi).Select(i => new KyKTModel
                {
                    Value = i.MaKyKT,
                    Khoi = i.KhoiLop,
                    Text = i.TenKyKT,
                    OrderNo = i.OrderNo,
                    GroupHocKy = i.TenKyKT.IndexOf("HKII") >= 0 ? "HKII" : "HKI",
                    GroupLoai = (i.TenKyKT.IndexOf("Ôn tập") > 0 || i.TenKyKT.IndexOf("ôn tập") > 0) ? "Ôn tập" : "Kiểm tra"
                });
                if (role == "bgh")
                {
                    tblkykts = tblkykts.Where(x => x.GroupLoai != "Ôn tập");
                }
                return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblkykts, loadOptions));
            }
            //return null;
        }
        [HttpGet]
        public async Task<HttpResponseMessage> GetByMaCauHoi(DataSourceLoadOptions loadOptions, string matruong, string maCauHois)
        {
            loadOptions.PrimaryKey = new[] { "Value" };
            List<int> _maCauHois = maCauHois.Split(',').ToList().ConvertAll<int>(x => x.ToInt16());
            var makykts = _uow.Query<tblBoCauHoi>().Where(x => _maCauHois.Contains(x.MaCauHoi.Id)).Select(x => new Value_Text
            {
                Value = x.MaKyKT.MaKyKT.ToString(),
                Text = x.MaKyKT.TenKyKT
            }).Distinct();


            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "MaKyKT" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(makykts, loadOptions));
        }
        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            //if (KTQuyenHan() == false) return Request.CreateErrorResponse(HttpStatusCode.Conflict, "Bạn không được phép thay đổi nội dung kỳ kiểm tra");
            var model = new tblKyKT(_uow);
            var viewModel = new APIQTKyKTViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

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

            return Request.CreateResponse(HttpStatusCode.Created, new { model.MaKyKT });
        }

        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            //if (KTQuyenHan() == false) return Request.CreateErrorResponse(HttpStatusCode.Conflict, "Bạn không được phép thay đổi nội dung kỳ kiểm tra");
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblKyKT>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTKyKTViewModel
            {
                MaKyKT = model.MaKyKT,
                TenKyKT = model.TenKyKT,
                ChoPhepKT = model.ChoPhepKT,
                MatMa = model.MatMa,
                HeSo = model.HeSo,
                TongSoCauHoi = model.TongSoCauHoi,
                MaTruong = model.MaTruong?.MaTruong,
                ThoiGianLamBai = model.ThoiGianLamBai,
                TronTL = model.TronTL,
                Show = model.Show,
                KhoiLop = stringToStringArray(model.KhoiLop),
                LuaChonPhanLoaiCauHoi = model.LuaChonPhanLoaiCauHoi,
                OrderNo = model.OrderNo,
                HienThiDiem = model.HienThiDiem,
            };

            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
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

            return Request.CreateResponse(HttpStatusCode.OK);
        }

        [HttpDelete]
        public async Task<HttpResponseMessage> Delete(FormDataCollection form)
        {
            if (KTQuyenHan() == false) return Request.CreateErrorResponse(HttpStatusCode.Conflict, "Bạn không được phép thay đổi nội dung kỳ kiểm tra");
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblKyKT>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
            return Request.CreateResponse(HttpStatusCode.OK);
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
        /// <summary>
        /// Kiểm tra quyền được thêm xóa sửa của kỳ kiểm tra
        /// </summary>
        /// <param name="cookie"></param>
        /// <returns></returns>
        private bool KTQuyenHan()
        {
            System.Web.HttpCookie user = System.Web.HttpContext.Current.Request.Cookies["User"];
            if (user == null) { return false; }
            if (user.Values["RoleType"] == "totruong") { return true; } else { return false; }
        }
        const string MA_KY_KT = nameof(tblKyKT.MaKyKT);
        const string TEN_KY_KT = nameof(tblKyKT.TenKyKT);
        const string CHO_PHEP_KT = nameof(tblKyKT.ChoPhepKT);
        const string MAT_MA = nameof(tblKyKT.MatMa);
        const string HE_SO = nameof(tblKyKT.HeSo);
        const string TONG_SO_CAU_HOI = nameof(tblKyKT.TongSoCauHoi);
        const string MA_TRUONG = nameof(tblKyKT.MaTruong);
        const string THOI_GIAN_LAM_BAI = nameof(tblKyKT.ThoiGianLamBai);
        const string TRON_TL = nameof(tblKyKT.TronTL);
        const string SHOW = nameof(tblKyKT.Show);
        const string KHOILOP = nameof(tblKyKT.KhoiLop);
        private void PopulateViewModel(APIQTKyKTViewModel viewModel, IDictionary values)
        {
            System.Web.HttpCookie user = System.Web.HttpContext.Current.Request.Cookies["User"];
            if (values.Contains(TEN_KY_KT))
            {
                viewModel.TenKyKT = Convert.ToString(values[TEN_KY_KT]);
            }
            if (values.Contains(CHO_PHEP_KT))
            {
                viewModel.ChoPhepKT = Convert.ToBoolean(values[CHO_PHEP_KT]);
            }
            if (values.Contains(MAT_MA))
            {
                viewModel.MatMa = Convert.ToString(values[MAT_MA]);
            }
            if (values.Contains(HE_SO))
            {
                viewModel.HeSo = Convert.ToInt16(values[HE_SO]);
            }
            if (values.Contains(TONG_SO_CAU_HOI))
            {
                viewModel.TongSoCauHoi = Convert.ToInt16(values[TONG_SO_CAU_HOI]);
            }
            if (values.Contains(THOI_GIAN_LAM_BAI))
            {
                viewModel.ThoiGianLamBai = Convert.ToInt32(values[THOI_GIAN_LAM_BAI]);
            }
            if (values.Contains(TRON_TL))
            {
                viewModel.TronTL = Convert.ToBoolean(values[TRON_TL]);
            }
            if (values.Contains(SHOW))
            {
                viewModel.Show = Convert.ToBoolean(values[SHOW]);
            }
            if (values.Contains(KHOILOP))
            {
                //Newtonsoft.Json.Linq.JArray jArray = Newtonsoft.Json.Linq.JArray.Parse(values[KHOILOP].ToString());
                viewModel.KhoiLop = ((Newtonsoft.Json.Linq.JArray)values[KHOILOP]).Select(i => i.ToString()).ToArray();
            }
            if (values.Contains("LuaChonPhanLoaiCauHoi"))
            {
                string chuoi = values["LuaChonPhanLoaiCauHoi"].ToString();
                Dictionary<int, int> phanTu = chuoi.Split(',').Select(pt => pt.Split(':')).ToDictionary(
                    pt => int.Parse(pt[0]),
                    pt => int.Parse(pt[1])
                );
                chuoi = string.Join(",", Enumerable.Range(1, 10).Select(i => $"{i}:{(phanTu.ContainsKey(i) ? phanTu[i] : 0)}"));
                viewModel.LuaChonPhanLoaiCauHoi = chuoi;
            }
            if (values.Contains("OrderNo"))
            {
                viewModel.OrderNo = Convert.ToInt16(values["OrderNo"]);
            }
            if (values.Contains("HienThiDiem"))
            {
                viewModel.HienThiDiem = Convert.ToBoolean(values["HienThiDiem"]);
            }

            string matruong = user.Values["MaTruong"];
            viewModel.MaTruong = matruong;
        }

        private async Task CopyToModelAsync(APIQTKyKTViewModel viewModel, tblKyKT model)
        {
            model.MaKyKT = viewModel.MaKyKT;
            model.TenKyKT = viewModel.TenKyKT;
            model.ChoPhepKT = viewModel.ChoPhepKT;
            model.MatMa = viewModel.MatMa;
            model.HeSo = viewModel.HeSo;
            model.TongSoCauHoi = viewModel.TongSoCauHoi;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(viewModel.MaTruong);
            model.ThoiGianLamBai = viewModel.ThoiGianLamBai;
            model.TronTL = viewModel.TronTL;
            model.Show = viewModel.Show;
            model.KhoiLop = string.Join(",", viewModel.KhoiLop);
            model.LuaChonPhanLoaiCauHoi = viewModel.LuaChonPhanLoaiCauHoi ?? string.Empty;
            model.OrderNo = viewModel.OrderNo;
            model.HienThiDiem = viewModel.HienThiDiem;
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
