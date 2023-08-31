using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.ModelBinding;
using System.Web.Razor.Tokenizer.Symbols;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    // If you need to use Data Annotation attributes, attach them to this view model instead of an XPO data model.
    public class DapAnViewModel
    {
        public string Value { get; set; }
        public string Text { get; set; }
    }
    public class APIQTCauHoiViewModelForGrid
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống nội dung")]
        public string NoiDung { get; set; }
        public string MaTruong { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống đáp án đúng")]
        public string DapAn { get; set; }
        public string Lop { get; set; }
        public int[] MaKyKTs { get; set; }
    } 
    public class APIQTCauHoiViewModelForChiTiet {
        /// <summary>
        /// Mã câu hỏi
        /// </summary>
        [Display(Name = "Mã câu hỏi")]
        public int Id { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống nội dung")]
        [Display(Name ="Nội dung")]
        public string NoiDung { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống Trả lời 1")]
        [Display(Name = "Trả lời 1")]
        public string TraLoi1 { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống Trả lời 2")]
        [Display(Name = "Trả lời 2")]
        public string TraLoi2 { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống Trả lời 3")]
        [Display(Name = "Trả lời 3")]
        public string TraLoi3 { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống Trả lời 4")]
        [Display(Name = "Trả lời 4")]
        public string TraLoi4 { get; set; }
        [Display(Name = "Trả lời 5")]
        public string TraLoi5 { get; set; }
        [Display(Name = "Trả lời 6")]
        public string TraLoi6 { get; set; }
        [Display(Name = "Trả lời 7")]
        public string TraLoi7 { get; set;}
        [Display(Name = "Trả lời 8")]
        public string TraLoi8 { get; set;}
        [Display(Name = "Hình ảnh nội dung")]
        public string NoiDungPicPath { get; set; }
        [Display(Name = "Trường")]
        public string MaTruong { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống Trả lời đúng")]
        [Display(Name = "Trả lời đúng")]
        public string[] DapAn { get; set; }
        [Required(ErrorMessage = "Không được bỏ trống lớp")]
        [Display(Name = "Lớp")]
        public string Lop { get; set; }
        [Display(Name = "Thuộc câu hỏi")]
        public int[] MaKyKTs { get; set; }
        [Display(Name = "Loại câu hỏi")]
        [Required(ErrorMessage = "Không được bỏ trống Loại câu hỏi")]
        public QuizType quizType { get; set; }
    }

    [Route("api/APIQTCauHoi/{action}", Name = "APIQTCauHoiApi")]
    public class APIQTCauHoiController : ApiController
    {
        // Make sure that the Global.asax.cs file contains the XPO Data Layer initialization code.
        // For additional information, refer to the following help topic: https://docs.devexpress.com/XPO/14810/design-time-features/data-model-wizard#4
        private UnitOfWork _uow = new UnitOfWork();

        /// <summary>
        /// Lấy thông tin câu hỏi từ bảng tblCauHoi
        /// </summary>
        /// <param name="loadOptions"></param>
        /// <param name="matruong"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<HttpResponseMessage> Get(DataSourceLoadOptions loadOptions,string matruong) {
            var tblcauhois = _uow.Query<tblCauHoi>().Where(x=>x.MaTruong.MaTruong.ToLower() == matruong.ToLower())
                .Select(i => new APIQTCauHoiViewModelForChiTiet {
                Id = i.Id,
                Lop = i.Lop,
                NoiDung = i.NoiDung,
                NoiDungPicPath = i.NoiDungPicPath??"NoImage.png",
                MaTruong = i.MaTruong.MaTruong,
                TraLoi1 = i.TraLoi1,
                TraLoi2= i.TraLoi2,
                TraLoi3 = i.TraLoi3,
                TraLoi4 = i.TraLoi4,
                TraLoi5 = i.TraLoi5, 
                TraLoi6 = i.TraLoi6,
                TraLoi7 = i.TraLoi7,
                TraLoi8 = i.TraLoi8,
                quizType=(QuizType)i.quizType,
                //DapAn = ToStringArray((QuizType)i.quizType, i.DapAn),
                DapAn = i.DapAn.ToStringArray(i.quizType),
                MaKyKTs=i.tblBoCauHois.Select(x=>x.MaKyKT.MaKyKT).ToArray(),
            });

            // If underlying data is a large SQL table, specify PrimaryKey and PaginateViaPrimaryKey.
            // This can make SQL execution plans more efficient.
            // For more detailed information, please refer to this discussion: https://github.com/DevExpress/DevExtreme.AspNet.Data/issues/336.
            loadOptions.PrimaryKey = new[] { "Id" };
            loadOptions.PaginateViaPrimaryKey = true;

            return Request.CreateResponse(await DataSourceLoader.LoadAsync(tblcauhois, loadOptions));
        }
        [HttpGet]
        public HttpResponseMessage GetDS(DataSourceLoadOptions loadOptions, string matruong)
        {
            string strSQL = "Select STUFF((SELECT ',' + Cast(MaKyKT as varchar) FROM tblBoCauHoi  where tblCauHoi.Id=macauhoi group by MaCauHoi,MaKyKT FOR  XML PATH('')) ,1,1,'') AS MaKyKTs,";
            strSQL += $" Id, Lop, NoiDung, COALESCE(NoiDungPicPath, 'NoImage.png') AS NoiDungPicPath, MaTruong, TraLoi1, TraLoi2, TraLoi3, TraLoi4, TraLoi5, TraLoi6, TraLoi7, TraLoi8, quizType, DapAn";
            strSQL += $" From tblCauHoi Where matruong='{matruong}' ";/* ORDER BY Lop, Id OFFSET {loadOptions.Skip} ROWS FETCH NEXT {loadOptions.Take} ROWS ONLY";*/
            //if (loadOptions.Filter == null && loadOptions.Group.Length>0) strSQL = "Select Lop From tblCauHoi Where matruong='nak' GROUP BY Lop ORDER BY Lop";
            var data =_uow.ExecuteQueryWithMetadata(strSQL);
            List<APIQTCauHoiViewModelForChiTiet> tblcauhois = data.CastTo<APIQTCauHoiViewModelForChiTiet>();
            return Request.CreateResponse( DataSourceLoader.Load(tblcauhois, loadOptions));
        }
        [HttpGet]
        public HttpResponseMessage GetDSTaoDeThi(DataSourceLoadOptions loadOptions, string matruong, string maCauHois)
        {
            string strSQL = "Select STUFF((SELECT ',' + Cast(MaKyKT as varchar) FROM tblBoCauHoi  where tblCauHoi.Id=macauhoi group by MaCauHoi,MaKyKT FOR  XML PATH('')) ,1,1,'') AS MaKyKTs,";
            strSQL += $" Id, Lop, NoiDung, COALESCE(NoiDungPicPath, 'NoImage.png') AS NoiDungPicPath, MaTruong, TraLoi1, TraLoi2, TraLoi3, TraLoi4, TraLoi5, TraLoi6, TraLoi7, TraLoi8, quizType, DapAn";
            strSQL += $" From tblCauHoi Where matruong='{matruong}' and Id in ({maCauHois}) ";/* ORDER BY Lop, Id OFFSET {loadOptions.Skip} ROWS FETCH NEXT {loadOptions.Take} ROWS ONLY";*/
            //if (loadOptions.Filter == null && loadOptions.Group.Length>0) strSQL = "Select Lop From tblCauHoi Where matruong='nak' GROUP BY Lop ORDER BY Lop";
            var data = _uow.ExecuteQueryWithMetadata(strSQL);
            List<APIQTCauHoiViewModelForChiTiet> tblcauhois = data.CastTo<APIQTCauHoiViewModelForChiTiet>();
            return Request.CreateResponse(DataSourceLoader.Load(tblcauhois, loadOptions));
        }
        /// <summary>
        /// Chèn thêm câu hỏi mới
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        [CustomAuth("gv","totruong")]
        public async Task<HttpResponseMessage> Post(FormDataCollection form) {
            var model = new tblCauHoi(_uow); 

            var viewModel = new APIQTCauHoiViewModelForChiTiet();
            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            bool valid= await CopyToModelAsync(viewModel, model);
            if (valid == false)
            {
                ModelState.AddModelError("NoiDung", new Exception("Số lượng {blank} không đủ với lựa chọn của đáp án"));
                return Request.CreateErrorResponse(HttpStatusCode.NotAcceptable, GetFullErrorMessage(ModelState));
            }
            await _uow.CommitChangesAsync();

            viewModel.Id = model.Id;

            XL_MaKyKTs(viewModel);

            return Request.CreateResponse(HttpStatusCode.Created, new { model.Id });
        }
        /// <summary>
        /// Cập nhật câu hỏi
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPut, System.Web.Mvc.ValidateInput(false)]
        public async Task<HttpResponseMessage> Put(FormDataCollection form) {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblCauHoi>(key, true);
            if(model == null)
                return Request.CreateResponse(HttpStatusCode.Conflict, "Object not found");

            var viewModel = new APIQTCauHoiViewModelForChiTiet {
                Id = model.Id,
                NoiDung = model.NoiDung,
                NoiDungPicPath = model.NoiDungPicPath,
                TraLoi1 = model.TraLoi1,
                TraLoi2 = model.TraLoi2,
                TraLoi3 = model.TraLoi3,
                TraLoi4 = model.TraLoi4,
                TraLoi5 = model.TraLoi5,
                TraLoi6 = model.TraLoi6,
                TraLoi7 = model.TraLoi7,
                TraLoi8 = model.TraLoi8,
                MaTruong = model.MaTruong?.MaTruong,
                DapAn = model.DapAn.Split('╥').ToArray(),
                Lop = model.Lop,
                quizType=(QuizType)model.quizType,
                MaKyKTs=model.tblBoCauHois.Select(x=>x.MaKyKT.MaKyKT).ToArray(),
            };

            var values = JsonConvert.DeserializeObject<IDictionary>(form.Get("values"));
            PopulateViewModel(viewModel, values);

            Validate(viewModel);
            if (!ModelState.IsValid)
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, GetFullErrorMessage(ModelState));

            bool valid = await CopyToModelAsync(viewModel, model);
            if (valid == false)
            {
                ModelState.AddModelError("NoiDung", "Số lượng {blank} không đủ với lựa chọn của đáp án");
                return Request.CreateErrorResponse(HttpStatusCode.NotAcceptable, GetFullErrorMessage(ModelState));
            }

            await _uow.CommitChangesAsync();

            try 
            { 
                return Request.CreateResponse(HttpStatusCode.OK); 
            }
            catch(Exception ex)
            {
                return Request.CreateErrorResponse(HttpStatusCode.BadRequest, ex.Message);
            }
        }

        [HttpDelete]
        public async Task Delete(FormDataCollection form) {
            var key = Convert.ToInt32(form.Get("key"));
            var model = _uow.GetObjectByKey<tblCauHoi>(key, true);
            string picName = model.NoiDungPicPath;
            _uow.Delete(model);
            await _uow.CommitChangesAsync();
            //Cần xử lý xóa hình ảnh của câu hỏi luôn
            string picPath = HttpContext.Current.Server.MapPath(Setting.GetImagePath + picName);
            if (System.IO.File.Exists(picPath))
            {
                System.IO.File.Delete(picPath);
            }
        }

        [HttpGet]
        public HttpResponseMessage GetListDapAn(DataSourceLoadOptions loadOptions,QuizType quizType)
        {
            List<DapAnViewModel> result = new List<DapAnViewModel>();
                tblCauHoi cauHoi = new tblCauHoi(_uow);
            if (quizType == QuizType.MotLuaChon || quizType == QuizType.NhieuLuaChon)
            {
                foreach (var field in cauHoi.GetType().GetProperties().Where(x => x.Name.Contains("TraLoi") && !x.Name.EndsWith("Path")))
                {
                    result.Add(new DapAnViewModel { Value = field.Name, Text = field.Name });
                }
            }
            else if (quizType == QuizType.GhepNoi)
            {
                result.Add(new DapAnViewModel
                {
                    Text = "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8",
                    Value = "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8"
                });
            }
            else if (quizType == QuizType.SapXep)
            {
                result.Add(new DapAnViewModel
                {
                    Text ="4 đáp án",
                    Value = "TraLoi1ßTraLoi2ßTraLoi3ßTraLoi4"
                });
                result.Add(new DapAnViewModel
                {
                    Text = "5 đáp án",
                    Value = "TraLoi1ßTraLoi2ßTraLoi3ßTraLoi4ßTraLoi5"
                });
                result.Add(new DapAnViewModel
                {
                    Text = "6 đáp án",
                    Value = "TraLoi1ßTraLoi2ßTraLoi3ßTraLoi4ßTraLoi5ßTraLoi6"
                });
            }     
            else if (quizType == QuizType.TuLuan)
            {
                result.Add(new DapAnViewModel
                {
                    Value="Giáo viên chấm điểm sau",
                    Text = "Giáo viên chấm điểm sau"
                });
            } 
            else if(quizType==QuizType.DragWord)
            {
                result.Add(new DapAnViewModel
                {
                    Text = "1 đáp án đầu",
                    Value = "TraLoi1"
                });
                result.Add(new DapAnViewModel
                {
                    Text = "2 đáp án đầu",
                    Value = "TraLoi1ßTraLoi2"
                });
                result.Add(new DapAnViewModel
                {
                    Text = "3 đáp án đầu",
                    Value = "TraLoi1ßTraLoi2ßTraLoi3"
                });
                result.Add(new DapAnViewModel
                {
                    Text = "4 đáp án đầu",
                    Value = "TraLoi1ßTraLoi2ßTraLoi3ßTraLoi4"
                });
            }    
            return Request.CreateResponse(DataSourceLoader.Load(result, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> tblDSTruongTHCSLookup(DataSourceLoadOptions loadOptions) {
            var lookup = from i in _uow.Query<tblDSTruongTHCS>()
                         orderby i.TenTruong
                         select new {
                             Value = i.MaTruong,
                             Text = i.TenTruong
                         };
            return Request.CreateResponse(await DataSourceLoader.LoadAsync(lookup, loadOptions));
        }

        const string ID = nameof(tblCauHoi.Id);
        const string NOI_DUNG = nameof(tblCauHoi.NoiDung);
        const string NOI_DUNG_PIC_PATH = nameof(tblCauHoi.NoiDungPicPath);
        const string TRA_LOI1 = nameof(tblCauHoi.TraLoi1);
        const string TRA_LOI2 = nameof(tblCauHoi.TraLoi2);
        const string TRA_LOI3 = nameof(tblCauHoi.TraLoi3);
        const string TRA_LOI4 = nameof(tblCauHoi.TraLoi4);
        const string TRA_LOI5 = nameof(tblCauHoi.TraLoi5);
        const string TRA_LOI6 = nameof(tblCauHoi.TraLoi6);
        const string TRA_LOI7 = nameof(tblCauHoi.TraLoi7);
        const string TRA_LOI8 = nameof(tblCauHoi.TraLoi8);
        const string MA_TRUONG = nameof(tblCauHoi.MaTruong);
        const string DAP_AN = nameof(tblCauHoi.DapAn);
        const string LOP = nameof(tblCauHoi.Lop);
        const string QUIZTYPE=nameof(tblCauHoi.quizType);
        const string MAKYKT = "MaKyKTs";

        private void PopulateViewModel(APIQTCauHoiViewModelForChiTiet viewModel, IDictionary values) {
            //if(values.Contains(ID)) {
            //    viewModel.Id = Convert.ToInt32(values[ID]);
            //}
            if(values.Contains(NOI_DUNG)) {
                viewModel.NoiDung = Convert.ToString(values[NOI_DUNG]);
            }
            if (values.Contains(NOI_DUNG_PIC_PATH))
            {
                viewModel.NoiDungPicPath = Convert.ToString(values[NOI_DUNG_PIC_PATH]);
            }
            if (values.Contains(TRA_LOI1)) {
                viewModel.TraLoi1 = Convert.ToString(values[TRA_LOI1]);
            }
            if(values.Contains(TRA_LOI2)) {
                viewModel.TraLoi2 = Convert.ToString(values[TRA_LOI2]);
            }
            if(values.Contains(TRA_LOI3)) {
                viewModel.TraLoi3 = Convert.ToString(values[TRA_LOI3]);
            }
            if(values.Contains(TRA_LOI4)) {
                viewModel.TraLoi4 = Convert.ToString(values[TRA_LOI4]);
            }
            if (values.Contains(TRA_LOI5))
            {
                viewModel.TraLoi5 = Convert.ToString(values[TRA_LOI5]);
            }
            if (values.Contains(TRA_LOI6))
            {
                viewModel.TraLoi6 = Convert.ToString(values[TRA_LOI6]);
            }
            if (values.Contains(TRA_LOI7))
            {
                viewModel.TraLoi7 = Convert.ToString(values[TRA_LOI7]);
            }
            if (values.Contains(TRA_LOI8))
            {
                viewModel.TraLoi8 = Convert.ToString(values[TRA_LOI8]);
            }
            if (values.Contains(MA_TRUONG)) {
                viewModel.MaTruong = Convert.ToString(values[MA_TRUONG]);
            }
            if (values.Contains(QUIZTYPE))
            {
                viewModel.quizType =(QuizType) Enum.ToObject(typeof(QuizType), values[QUIZTYPE]);
            }
            if(values.Contains(DAP_AN)) {
                List<string> list = new List<string>();
                list = ((Newtonsoft.Json.Linq.JArray)values[DAP_AN]).Select(i => i.ToString()).ToList();
                viewModel.DapAn = list.ToArray();
                //viewModel.DapAn= Convert.ToString(values[DAP_AN]);
            }
            if(values.Contains(LOP)) {
                viewModel.Lop = Convert.ToString(values[LOP]);
            }
            if (values.Contains(MAKYKT))
            {
                List<int> vs=new List<int>();
                vs = ((Newtonsoft.Json.Linq.JArray)values[MAKYKT]).Select(i => Convert.ToInt32(i)).ToList();
                viewModel.MaKyKTs = vs.ToArray();
            }
        }
        /// <summary>
        /// Xử lý đưa dữ liệu mới vào model. Điều chỉnh code ở đâu nhớ điều chỉnh bên QTCauHoiController
        /// </summary>
        /// <param name="viewModel">Dữ liệu từ View</param>
        /// <param name="model">Dữ liệu sẽ được cập nhật vào database</param>
        /// <returns></returns>
        private async Task<bool> CopyToModelAsync(APIQTCauHoiViewModelForChiTiet viewModel, tblCauHoi model) {
            string chuoiKiemTra = "<span class=\"dx-variable\" data-var-start-esc-char=\"\" data-var-end-esc-char=\"\" data-var-value=\"{blank}\">﻿<span contenteditable=\"false\">{blank}</span>﻿</span>";
            System.Web.HttpCookie user = System.Web.HttpContext.Current.Request.Cookies["User"];
            string matruong = user.Values["MaTruong"];
            string noidung = viewModel.NoiDung;
            if (noidung.Left(3) == "<p>")
            {
                noidung = noidung.Substring(3, noidung.Length - 3);//Xóa <p> đầu nội dung
                noidung = noidung.Remove(noidung.IndexOf("</p>"), 4);
            }
            model.Id = viewModel.Id;
            model.quizType =(short) viewModel.quizType;
            model.NoiDung = noidung;
            model.NoiDungPicPath = viewModel.NoiDungPicPath;
            model.TraLoi1 = viewModel.TraLoi1;
            model.TraLoi2 = viewModel.TraLoi2;
            model.TraLoi3 = viewModel.TraLoi3;
            model.TraLoi4 = viewModel.TraLoi4;
            model.TraLoi5 = viewModel.TraLoi5;
            model.TraLoi6 = viewModel.TraLoi6;
            model.TraLoi7 = viewModel.TraLoi7;
            model.TraLoi8 = viewModel.TraLoi8;
            model.MaTruong = await _uow.GetObjectByKeyAsync<tblDSTruongTHCS>(matruong);
            switch (model.quizType) {
                case (short)QuizType.MotLuaChon://Một lựa chọn và Sắp xếp và điền khuyết chỉ lấy đáp án đầu tiên
                case (short)QuizType.SapXep:
                case (short)QuizType.DragWord:
                    model.DapAn = viewModel.DapAn[0].ToString();
                    int count = (model.NoiDung.Length - model.NoiDung.Replace(chuoiKiemTra, "").Length)/chuoiKiemTra.Length;
                    if (model.DapAn.Split('ß').Length < count) 
                        return false;
                    break;
                case (short)QuizType.NhieuLuaChon:
                    model.DapAn = viewModel.DapAn.ToString("╥");
                    break;
                case (short)QuizType.GhepNoi:
                    model.DapAn = "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8";
                    break;
                case (short)QuizType.TuLuan:
                    model.DapAn = "Giáo viên chấm điểm sau";
                    break;
            }
            
            model.Lop = viewModel.Lop;
            //Xử lý chỗ này để thêm vào và bớt ra mã kỳ kt trong bộ câu hỏi
            if (viewModel.MaKyKTs != null)
            {
                XL_MaKyKTs(viewModel);
            }
            return true;
        }
        private void XL_MaKyKTs(APIQTCauHoiViewModelForChiTiet viewModel)
        {
            string sqlDelete = $"Delete tblBoCauHoi where MaCauHoi={viewModel.Id} and MaKyKT in (";
            string sqlInsert = "Insert tblBoCauHoi(MaCauHoi,MaKyKT) values(";

            bool cx = false;//cờ kiểm tra có xóa
            bool ct = false;//cờ kiểm tra có thêm
            #region    chú thích          
            //1. Lấy toàn bộ thông tin của mã câu hỏi có trong bảng BoCauHoi
            //Lúc đó sẽ có toàn bộ danh sách CauHoi.Id và KyKT.Id
            //2. nếu KyKT.Id không có trong MaKyKTs thì là người dùng vừa bỏ ra - chạy câu lệnh xóa
            //nếu KyKT.Id có trong MaKyKTs thì có sẵn - không cần làm gì với nó
            //nếu MaKyKT không có trong KyKT.Id thì có nghĩa là người dùng vừa thêm vào - chạy câu lệnh thêm
            #endregion
            //Câu lệnh lấy toàn bộ thông tin của bộ câu hỏi liên quan đến Mã câu hỏi
            List<tblBoCauHoi> dsMaCauHoi_BoCauHoi = _uow.Query<tblBoCauHoi>().Where(x => x.MaCauHoi.Id == viewModel.Id).Select(x => x).ToList();
            List<int> KyKTCus = new List<int>();
            KyKTCus = dsMaCauHoi_BoCauHoi.Select(x => x.MaKyKT.MaKyKT).ToList();
            foreach (int k in KyKTCus)
            {
                if (!viewModel.MaKyKTs.Contains(k))
                {
                    cx = true;
                    sqlDelete += k.ToString() + ", ";
                }
            }
            sqlDelete = sqlDelete.Substring(0, sqlDelete.Length - 2) + ");";
            //Tạo câu lệnh thêm bộ câu hỏi mới
            List<int> KyKTMois = new List<int>();
            if (viewModel.MaKyKTs == null) return;
            KyKTMois = viewModel.MaKyKTs.Except(KyKTCus).ToList();
            foreach (int k in KyKTMois)
            {
                ct = true;
                sqlInsert += viewModel.Id + ", " + k + "), (";//Dấu , đầu là phân cách từng Field; dấu , sau để kết thúc dòng lệnh
            }
            sqlInsert = sqlInsert.Substring(0, sqlInsert.Length - 4) + ");";
            if (cx && viewModel.Id != 0) _uow.ExecuteNonQuery(sqlDelete);
            if (ct && viewModel.Id != 0) _uow.ExecuteNonQuery(sqlInsert);
        }
        private string GetFullErrorMessage(ModelStateDictionary modelState) {
            var messages = new List<string>();

            foreach(var entry in modelState) {
                foreach(var error in entry.Value.Errors)
                    messages.Add(error.ErrorMessage);
            }

            return String.Join(" ", messages);
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                _uow.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
#region old code

#endregion