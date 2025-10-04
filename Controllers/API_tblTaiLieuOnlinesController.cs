using DevExpress.DashboardWeb.Native;
using DevExpress.Data.Filtering;
using DevExpress.Web.Internal;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExpress.XtraSpreadsheet.DocumentFormats.Xlsb;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.Graph.Groups.Item.Calendar.AllowedCalendarSharingRolesWithUser;
using Microsoft.Graph.Models;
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
    #region Class
    // If you need to use Data Annotation attributes, attach them to this view model instead of an XPO data model.
    public class API_tblTaiLieuOnlinesViewModel
    {
        public int Id { get; set; }
        public int Lop { get; set; }
        public string Loai { get; set; }
        public string Url { get; set; }
        public string Mon { get; set; }
        public string TenGV { get; set; }
        public string UrlEdit { get; set; }
        public string MatKhau { get; set; }
        public int count_click { get; set; }
        public bool show { get; set; }
        public string Email { get; set; }
        public List<string> urlToTruong { get; set; }
        public List<TextValueViewModel> urlToTruong_T_V { get; set; }
        public DateOnly expireDate { get; set; }
    }
    public class urlTTruong
    {
        public string url { get; set; }
        public string displayText { get; set; }
    }
    public static class TypeOfLink
    {
        /// <summary>
        /// Loại này là học sinh vào học không cần có mật khẩu, tài liệu phổ biến
        /// </summary>
        public const string HocSinh = "hocsinh";
        /// <summary>
        /// Loại ngày là của giáo viên vào và cần mật khẩu
        /// </summary>
        public const string GiaoVienPassword = "gvpassword";
        /// <summary>
        /// Loại này là của giáo viên nhưng có thể thêm và xoá
        /// </summary>
        public const string GiaoVienEdit = "gvedit";
        /// <summary>
        /// Loại này là của từng môn học
        /// </summary>
        public const string MonHoc = "monhoc";
        /// <summary>
        /// Loại này là của từng môn tương ứng với khối lớp
        /// </summary>
        public const string MonHocLop = "monhoc_lop";
        /// <summary>
        /// Loại này là của tổ trưởng phân công đưa bài chung cho cả tổ
        /// </summary>
        public const string DungChung = "dungchung";
    }
    public class LinkTaiLieu
    {
        public string DisplayText { get; set; }
        public string UrlLink { get; set; }
        public string TypeOfLink { get; set; }
        public string FileID { get; set; }
        public DateTime ExpireDate { get; set; }
        public short Lop { get; set; }
        public string Password { get; set; } = null;
        public bool show { get; set; }
    }
    public class ThongTinGV
    {
        public string TenGV { get; set; }
        public string Email { get; set; }
        public string Mon { get; set; }
    }
    public class ThongTinGiaoVienViewModel
    {
        public string key { get; set; }
        public ThongTinGV ThongTinGV { get; set; }
        public List<LinkTaiLieu> LinkDungChung { get; set; }
        public LinkTaiLieu LinkReadOnly { get; set; }
        public LinkTaiLieu LinkEdit { get; set; }
    }
    #endregion Class
    [Route("api/API_tblTaiLieuOnlines/{action}", Name = "API_tblTaiLieuOnlinesApi")]
    public class API_tblTaiLieuOnlinesController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        // Cache for DisplayText lookups to avoid N+1 queries
        private Dictionary<string, string> _urlDisplayTextCache = null;

        private Dictionary<string, string> GetUrlDisplayTextCache()
        {
            if (_urlDisplayTextCache == null)
            {
                _urlDisplayTextCache = _uow.Query<tblTaiLieuLink>()
                    .Select(x => new { UrlLink = x.UrlLink.Trim(), x.DisplayText })
                    .ToDictionary(x => x.UrlLink, x => x.DisplayText);
            }
            return _urlDisplayTextCache;
        }

        #region Code mới (Đang dùng)===============================================================================================================================
        /// <summary>
        /// Lấy thông tin link tài liệu dùng chung để dùng cho combo box học liệu dùng chung - customStore của devextreme
        /// </summary>
        /// <param name="loadOptions"></param>
        /// <param name="typeOfLink"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<HttpResponseMessage> getListDungChung(DataSourceLoadOptions loadOptions)
        {
            var tbltailieuonlines = _uow.Query<tblTaiLieuLink>().Where(z => z.TypeOfLink==TypeOfLink.DungChung).Select(x => new LinkTaiLieu {
                DisplayText = x.DisplayText,
                UrlLink = x.UrlLink,
                //TypeOfLink = x.TypeOfLink,
                //FileID = x.fileId,
                //Lop = x.Lop,
                //ExpireDate = x.expireDate,
                //show = x.show

            });
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbltailieuonlines, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> getListMon(DataSourceLoadOptions loadOptions)
        {
            var result = _uow.Query<tblTaiLieuLink>().Where(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit).Select(i => new
            {
                Text = i.Mon,
                Value = i.Mon,
            }).Distinct();
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(result, loadOptions));
        }

        /// <summary>
        /// Lấy thông tin toàn bộ dữ liệu theo giáo viên
        /// </summary>
        /// <param name="loadOptions"></param>
        /// <param name="lop"></param>
        /// <param name="typeOfLink"></param>
        /// <returns></returns>
        public async Task<HttpResponseMessage> getListTaiLieu(DataSourceLoadOptions loadOptions)
        {
            string tenGV = null;
            try
            {
                // Fetch ALL data in ONE query instead of multiple queries per teacher
                var allLinks = await _uow.Query<tblTaiLieuLink>()
                    .Where(x => x.TypeOfLink!=TypeOfLink.HocSinh && x.show==true)
                    .Select(x => new
                    {
                        x.TenGV,
                        x.email,
                        x.Mon,
                        x.TypeOfLink,
                        x.DisplayText,
                        x.UrlLink,
                        x.fileId,
                        x.Lop,
                        x.expireDate,
                        x.MatKhau,
                        x.show
                    })
                    .ToListAsync();

                // Filter by tenGV if provided
                if (!string.IsNullOrEmpty(tenGV))
                {
                    allLinks = allLinks.Where(x => x.TenGV == tenGV).ToList();
                }

                // Group by teacher in memory
                var groupedByTeacher = allLinks
                    .GroupBy(x => new { x.TenGV, x.email})
                    .OrderBy(g => g.Key.TenGV);

                var result = new List<ThongTinGiaoVienViewModel>();

                foreach (var group in groupedByTeacher)
                {
                    // Filter once for GiaoVienEdit type to determine if this teacher should be included
                    // để lấy thông tin giáo viên trước rồi sau đó mới thêm những liên kết khác sau! phải chọn GiaoVienEdit là vì khi cung cấp tài nguyên mới mọi người đều có edit
                    var hasEditLinks = group.Any(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit);
                    if (!hasEditLinks)
                        continue;

                    ThongTinGiaoVienViewModel thongTinGV = new ThongTinGiaoVienViewModel();
                    thongTinGV.key = group.Single(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit).Mon;
                    
                    thongTinGV.ThongTinGV = new ThongTinGV
                    {
                        TenGV = group.Key.TenGV,
                        Email = group.Key.email,
                        Mon = group.Single(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit).Mon,
                    };

                    thongTinGV.LinkReadOnly = group
                            .Where(x => x.TypeOfLink == TypeOfLink.GiaoVienPassword)
                            .Select(x => new LinkTaiLieu
                            {
                                DisplayText = x.DisplayText,
                                UrlLink = x.UrlLink,
                                TypeOfLink = x.TypeOfLink,
                                FileID = x.fileId,
                                Lop = x.Lop,
                                ExpireDate = x.expireDate,
                                Password = x.MatKhau,
                                show = x.show
                            }).SingleOrDefault();

                    thongTinGV.LinkDungChung = group
                            .Where(x => x.TypeOfLink == TypeOfLink.DungChung)
                            .Select(x => new LinkTaiLieu
                            {
                                DisplayText = x.DisplayText,
                                UrlLink = x.UrlLink,
                                TypeOfLink = x.TypeOfLink,
                                FileID = x.fileId,
                                Lop = x.Lop,
                                ExpireDate = x.expireDate,
                                show = x.show
                            })
                            .ToList();
                    thongTinGV.LinkEdit = group
                            .Where(x => x.TypeOfLink == TypeOfLink.GiaoVienEdit)
                            .Select(x => new LinkTaiLieu
                            {
                                DisplayText = x.DisplayText,
                                UrlLink = x.UrlLink,
                                TypeOfLink = x.TypeOfLink,
                                FileID = x.fileId,
                                Lop = x.Lop,
                                ExpireDate = x.expireDate,
                                show = x.show
                            }).SingleOrDefault();

                    result.Add(thongTinGV);
                }

                return Request.CreateResponse(HttpStatusCode.OK, result);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        [HttpGet]
        public async Task<HttpResponseMessage> getFileID(string Url)
        {
            SharePointTaiLieuHelper sharePoint = new SharePointTaiLieuHelper();
            //_=sharePoint.GetAccessToken();
            string id =await sharePoint.GetRootId("Anh 6");
            return Request.CreateResponse(HttpStatusCode.OK, id);
        }

        [HttpPost] //chưa xong
        public HttpResponseMessage AddNew([FromBody] ThongTinGiaoVienViewModel model)
        {
            // Kiểm tra nếu dữ liệu không map được
            if (model == null)
            {
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Dữ liệu trống hoặc sai format");
            }

            try
            {
                using (UnitOfWork unit = new UnitOfWork())
                {
                    tblTaiLieuLink readOnlyLink = new tblTaiLieuLink(unit);
                    //Xử lý thêm gvPassword
                    readOnlyLink.DisplayText = model.ThongTinGV.TenGV;
                    readOnlyLink.UrlLink = model.LinkReadOnly.UrlLink;
                    readOnlyLink.TypeOfLink = model.LinkReadOnly.TypeOfLink;
                    readOnlyLink.fileId = model.LinkReadOnly.FileID;
                    readOnlyLink.Mon = model.ThongTinGV.Mon;
                    readOnlyLink.TenGV = model.ThongTinGV.TenGV;
                    readOnlyLink.MatKhau = model.LinkReadOnly.Password;
                    readOnlyLink.Lop = -1;
                    readOnlyLink.show = true;
                    readOnlyLink.email = model.ThongTinGV.Email;
                    readOnlyLink.expireDate = model.LinkReadOnly.ExpireDate;
                    readOnlyLink.Save();

                    //Xử lý thêm gvEdit
                    tblTaiLieuLink editLink = new tblTaiLieuLink(unit);
                    editLink.DisplayText = model.ThongTinGV.TenGV;
                    editLink.UrlLink = model.LinkEdit.UrlLink;
                    editLink.TypeOfLink = model.LinkEdit.TypeOfLink;
                    editLink.fileId = model.LinkEdit.FileID;
                    editLink.Mon = model.ThongTinGV.Mon;
                    editLink.TenGV = model.ThongTinGV.TenGV;
                    editLink.MatKhau = model.LinkEdit.Password;
                    editLink.Lop = -1;
                    editLink.show = true;
                    editLink.email = model.ThongTinGV.Email;
                    editLink.expireDate = model.LinkEdit.ExpireDate;
                    editLink.Save();

                    //unit.CommitChanges();
                    //Xử lý thêm DungChung
                    foreach(var link in model.LinkDungChung)
                    {
                        tblTaiLieuLink dungChungLink = new tblTaiLieuLink(unit);
                        tblTaiLieuLink linkDB = unit.Query<tblTaiLieuLink>().SingleOrDefault(x => x.UrlLink == link.UrlLink);
                        var properties = linkDB.GetType().GetProperties(System.Reflection.BindingFlags.Public | 
                                                                        System.Reflection.BindingFlags.Instance |
                                                                        System.Reflection.BindingFlags.DeclaredOnly);

                        foreach (var pro in properties)
                        {
                            if(dungChungLink.GetType().GetProperties().AsEnumerable().Where(x=>x.Name==pro.Name).Any())
                                dungChungLink.GetType().GetProperty(pro.Name).SetValue(dungChungLink, pro.GetValue(linkDB));
                        }
                        dungChungLink.TenGV = model.ThongTinGV.TenGV;
                        dungChungLink.email = model.ThongTinGV.Email;
                        dungChungLink.Save();
                    };
                    unit.CommitChanges();
                }    
                    
                    // Thực hiện logic lưu Database tại đây...

                    return Request.CreateResponse(HttpStatusCode.Created, 1);
            }
            catch (Exception ex)
            {
                return Request.CreateResponse(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        [HttpPut]
        public HttpResponseMessage Edit([FromBody] ThongTinGiaoVienViewModel model)
        {
            // Kiểm tra nếu dữ liệu không map được
            if (model == null)
            {
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Dữ liệu trống hoặc sai format");
            }
            try
            {
                using (UnitOfWork unit = new UnitOfWork())
                {
                    // Lấy dữ liệu cũ từ database
                    var existingReadOnlyLink = unit.Query<tblTaiLieuLink>().SingleOrDefault(x => x.UrlLink == model.LinkReadOnly.UrlLink);
                    var existingEditLink = unit.Query<tblTaiLieuLink>().SingleOrDefault(x => x.UrlLink == model.LinkEdit.UrlLink);
                    var existingDungChungLinks = unit.Query<tblTaiLieuLink>().Where(x => model.LinkDungChung.Select(dc => dc.UrlLink).Contains(x.UrlLink)).ToList();
                    // Cập nhật dữ liệu mới vào các đối tượng đã tồn tại
                    if (existingReadOnlyLink != null)
                    {
                        existingReadOnlyLink.DisplayText = model.ThongTinGV.TenGV;
                        existingReadOnlyLink.fileId = model.LinkReadOnly.FileID;
                        existingReadOnlyLink.Mon = model.ThongTinGV.Mon;
                        existingReadOnlyLink.TenGV = model.ThongTinGV.TenGV;
                        existingReadOnlyLink.MatKhau = model.LinkReadOnly.Password;
                        existingReadOnlyLink.Lop = -1;
                        existingReadOnlyLink.show = true;
                        existingReadOnlyLink.email = model.ThongTinGV.Email;
                        existingReadOnlyLink.expireDate = model.LinkReadOnly.ExpireDate;
                    }
                    if (existingEditLink != null)
                    {
                        existingEditLink.DisplayText = model.ThongTinGV.TenGV;
                        existingEditLink.fileId = model.LinkEdit.FileID;
                        existingEditLink.Mon = model.ThongTinGV.Mon;
                        existingEditLink.TenGV = model.ThongTinGV.TenGV;
                        existingEditLink.MatKhau = model.LinkEdit.Password;
                        existingEditLink.Lop = -1;
                        existingEditLink.show = true;
                        existingEditLink.email = model.ThongTinGV.Email;
                        existingEditLink.expireDate = model.LinkEdit.ExpireDate;
                    }
                    foreach (var link in model.LinkDungChung)
                    {
                        var existingDungChungLink = existingDungChungLinks.SingleOrDefault(x => x.UrlLink == link.UrlLink);
                        if (existingDungChungLink != null)
                        {
                            existingDungChungLink.DisplayText = link.DisplayText;
                            existingDungChungLink.fileId = link.FileID;
                            existingDungChungLink.Mon = model.ThongTinGV.Mon;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
            return Request.CreateResponse(HttpStatusCode.OK);
        }//đang làm ở đây!
        
        #endregion Code mới (Đang dùng)============================================================================================================================

        #region Code cũ (Chưa xoá)===============================================================================================================================
        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions, int lop = 6, string loai = "hs")
        {
            var tbltailieuonlines = _uow.Query<tblTaiLieuOnline>().Where(x => (x.Lop == lop && x.Loai == loai) || (x.Mon == loai && x.Loai != "hs")).Select(i => new API_tblTaiLieuOnlinesViewModel
            {
                Id = i.Id,
                Lop = i.Lop,
                Loai = i.Loai,
                Url = i.Url,
                Mon = i.Mon,
                TenGV = i.TenGV,
                UrlEdit = i.UrlEdit,
                MatKhau = i.MatKhau,
                count_click = i.count_click,
                show = i.show,
                urlToTruong = splitUrl(i.urlToTruong),
                urlToTruong_T_V = splitUrl_(i.urlToTruong),
                Email = i.Email
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            // loadOptions.PrimaryKey = new[] { "Id" };
            // loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbltailieuonlines, loadOptions));
        }
        [HttpGet]
        public async Task<HttpResponseMessage> Get_TaiLieuLink(DataSourceLoadOptions loadOptions)
        {
            var tbltailieuonlines = _uow.Query<tblTaiLieuOnline>().Where(x => x.Loai == "gv" && x.show==true).Select(i => new API_tblTaiLieuOnlinesViewModel
            {
                Id = i.Id,
                Lop = i.Lop,
                Loai = i.Loai,
                Url = i.Url,
                Mon = i.Mon,
                TenGV = i.TenGV,
                UrlEdit = i.UrlEdit,
                MatKhau = i.MatKhau,
                count_click = i.count_click,
                show = i.show,
                urlToTruong = splitUrl(i.urlToTruong),
                Email=i.Email,
            });
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbltailieuonlines, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> Get_LinkTaiLieu(DataSourceLoadOptions loadOptions,string loai = TypeOfLink.DungChung)
        {
            var tbltailieulink = _uow.Query<tblTaiLieuLink>().Where(x => x.TypeOfLink == loai).Select(i => new TextValueViewModel
            {
                Text=i.DisplayText.Trim(),
                Value=i.UrlLink.Trim(),
            });

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tbltailieulink, loadOptions));
        }
        private List<string> splitUrl(string url)
        {
            List<string> result = new List<string>();
            string[] lv1 = url.Split(';');
            if (lv1.Length == 0 || lv1[0] == "-1") return null;
            foreach (string lv in lv1)
            {
                string[] lv2 = lv.Split('@');
                string Value = lv2[1].Trim();
                result.Add(Value);
            }
            return result;
        }
        private List<TextValueViewModel> splitUrl_(string url)
        {
            List<TextValueViewModel> result = new List<TextValueViewModel>();
            string[] lv1 = url.Split(';');
            if (lv1.Length == 0 || lv1[0] == "-1") return null;
            foreach (string lv in lv1)
            {
                string[] lv2 = lv.Split('@');
                TextValueViewModel urlTTruong = new TextValueViewModel();
                urlTTruong.Value = lv2[1].Trim();
                urlTTruong.Text = lv2[0].Trim();
                result.Add(urlTTruong);
            }

            return result;
        }
        #endregion Code cũ (Chưa xoá)==============================================================================================================================

        #region Code CURD===============================================================================================================================
        [HttpPost]
        public async Task<HttpResponseMessage> Post(FormDataCollection form)
        {
            var model = new tblTaiLieuOnline(_uow);
            var viewModel = new API_tblTaiLieuOnlinesViewModel();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));

            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            CopyToModel(viewModel, model);

            await _uow.CommitChangesAsync();

            return Request.CreateResponse(HttpStatusCode.Created, new { model.Id });
        }

        [HttpPost]
        public async Task<HttpResponseMessage> UpdateCount(int Id)
        {
            try
            {
                await _uow.ExecuteNonQueryAsync($"EXEC UpdateCountIntblTaiLieuOnline {Id}");
                return Request.CreateResponse(HttpStatusCode.OK);
            }
            catch
            {
                return Request.CreateResponse(HttpStatusCode.Conflict);
            }
        }
        [HttpPut]
        public async Task<HttpResponseMessage> Put(FormDataCollection form)
        {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblTaiLieuOnline>(key, true);
            if (model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new API_tblTaiLieuOnlinesViewModel
            {
                Id = model.Id,
                Lop = model.Lop,
                Loai = model.Loai,
                Url = model.Url,
                Mon = model.Mon,
                TenGV = model.TenGV,
                MatKhau = model.MatKhau,
                show = model.show,
                UrlEdit = model.UrlEdit,
                urlToTruong = splitUrl(model.urlToTruong),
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
            var model = _uow.GetObjectByKey<tblTaiLieuOnline>(key, true);

            _uow.Delete(model);
            await _uow.CommitChangesAsync();
        }


        const string ID = nameof(tblTaiLieuOnline.Id);
        const string LOP = nameof(tblTaiLieuOnline.Lop);
        const string LOAI = nameof(tblTaiLieuOnline.Loai);
        const string URL = nameof(tblTaiLieuOnline.Url);
        const string MON = nameof(tblTaiLieuOnline.Mon);
        const string TEN_GV = nameof(tblTaiLieuOnline.TenGV);
        const string MK = nameof(tblTaiLieuOnline.MatKhau);
        const string SHOW = nameof(tblTaiLieuOnline.show);
        const string URLTOTRUONG = nameof(tblTaiLieuOnline.urlToTruong);
        const string EMAIL = nameof(tblTaiLieuOnline.Email);
        const string URLEDIT = nameof(tblTaiLieuOnline.UrlEdit);
        private void PopulateViewModel(API_tblTaiLieuOnlinesViewModel viewModel, IDictionary values)
        {
            if (values.Contains(ID))
            {
                viewModel.Id = Convert.ToInt32(values[ID]);
            }
            if (values.Contains(LOP))
            {
                viewModel.Lop = Convert.ToInt32(values[LOP]);
            }
            if (values.Contains(LOAI))
            {
                viewModel.Loai = Convert.ToString(values[LOAI]);
            }
            if (values.Contains(URL))
            {
                viewModel.Url = Convert.ToString(values[URL]);
            }
            if (values.Contains(MON))
            {
                viewModel.Mon = Convert.ToString(values[MON]);
            }
            if (values.Contains(TEN_GV))
            {
                viewModel.TenGV = Convert.ToString(values[TEN_GV]);
            }
            if (values.Contains(MK))
            {
                viewModel.MatKhau = Convert.ToString(values[MK]);
            }
            if (values.Contains(SHOW))
            {
                viewModel.show = Convert.ToBoolean(values[SHOW]);
            }
            if (values.Contains(URLEDIT))
            {
                viewModel.UrlEdit = Convert.ToString(values[URLEDIT]);
            }
            if (values.Contains(EMAIL))
            {
                viewModel.Email = Convert.ToString(values[EMAIL]);
            }
            if (values.Contains(URLTOTRUONG))
            {
                // Xử lý array of objects từ frontend
                var urlToTruongData = values[URLTOTRUONG];
                if (urlToTruongData is IEnumerable<object> enumerable)
                {
                    viewModel.urlToTruong = enumerable.Select(x=>x.ToString()).ToList();
                }
                else
                {
                    viewModel.urlToTruong = new List<string>();
                }
            }
        }

        private void CopyToModel(API_tblTaiLieuOnlinesViewModel viewModel, tblTaiLieuOnline model)
        {
            model.Id = viewModel.Id;
            model.Lop = viewModel.Lop;
            model.Loai = viewModel.Loai;
            model.Url = viewModel.Url;
            model.Mon = viewModel.Mon;
            model.TenGV = viewModel.TenGV;
            model.show = viewModel.show;
            model.MatKhau = viewModel.MatKhau;
            model.UrlEdit = viewModel.UrlEdit;
            model.Email = viewModel.Email;
            
            if (viewModel.urlToTruong != null && viewModel.urlToTruong.Any())
            {
                var cache = GetUrlDisplayTextCache();
                var urlPairs = new List<string>();
                
                foreach (string urlString in viewModel.urlToTruong)
                {
                    try
                    {
                        var trimmedUrl = urlString.Trim();
                        string displayText = cache.ContainsKey(trimmedUrl) ? cache[trimmedUrl] : "Link";
                        urlPairs.Add($"{displayText}@{trimmedUrl}");
                    }
                    catch
                    {
                        urlPairs.Add($"Link@{urlString}");
                    }
                }
                model.urlToTruong = string.Join(";", urlPairs);
            }
            else
            {
                model.urlToTruong = "-1";
            }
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
        #endregion Code CURD===============================================================================================================================
    }
    
}
