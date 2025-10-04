using DevExpress.Data.Filtering;
using DevExpress.Utils;
using DevExpress.Xpo;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TracNghiemHocSinh.Code;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;
using static DevExpress.Xpo.Helpers.AssociatedCollectionCriteriaHelper;

namespace TracNghiemHocSinh.Controllers
{
    public class LamBaiv3Controller : Controller
    {
        #region Khai báo _uow và dispose
        private UnitOfWork _uow = new UnitOfWork();

        [AllowAnonymous]
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _uow.Dispose();
            }
            base.Dispose(disposing);
        }
        #endregion
        // GET: LamBaiv3
        [CustomAuth("hs")]
        public ActionResult Index(string makykt, string idhs, string lop)
        {
            //SharePointHelper sharePointHelper = new SharePointHelper();
            //string folderUpload = "2024-2025" + "\\" + "nak" + "\\" + "HKII - Kiểm tra cuối kỳ - lớp 8" + "\\" + "8A6";
            //string s=await sharePointHelper.GetFileId(folderUpload+"\\25.NGUYỄN TRẦN AN NHƯ-6664735.pptx");
            string _makykt, _idhs;
            EncryptionResult encryptionResult = new EncryptionResult();
            
            //Không có dữ liệu thì redirect về trang danh sách kỳ thi
            if (string.IsNullOrWhiteSpace(makykt) || string.IsNullOrWhiteSpace(idhs) || string.IsNullOrWhiteSpace(lop)) return RedirectToAction("DsKyThi", "Home");

            try
            {
                #region Giải mã dữ liệu - Những dữ liệu này được mã hóa khi gửi từ trang danh sách kỳ thi - nếu ko giải mã được thì không cho vào trang làm bài
                (_makykt, encryptionResult) = makykt.DecryptWithResult();
                if (encryptionResult == EncryptionResult.Error)
                {
                    LamBaiV3Model model = new LamBaiV3Model
                    {
                        EncryptionResult = encryptionResult,
                        DataFound = DataFound.Error,
                        Message = "Mã kỳ thi không hợp lệ! Vui lòng kiểm tra lại!",
                    };
                    return View(model);
                }
                (_idhs, encryptionResult) = idhs.DecryptWithResult();
                if (encryptionResult == EncryptionResult.Error)
                {
                    LamBaiV3Model model = new LamBaiV3Model
                    {
                        EncryptionResult = encryptionResult,
                        DataFound = DataFound.Error,
                        Message = "Mã học sinh không hợp lệ! Vui lòng kiểm tra lại!",
                    };
                    return View(model);
                }

                #endregion

                ///Nếu giải mã thành công thì tạo một bộ thông tin học sinh mới với dữ liệu đã được giải mã

                tblHocSinh hocSinh = _uow.GetObjectByKey<tblHocSinh>(_idhs.ToInt32());
                if(hocSinh == null)
                {
                    LamBaiV3Model model = new LamBaiV3Model
                    {
                        EncryptionResult = EncryptionResult.Error,
                        DataFound = DataFound.NotFound,
                        Message = "Không tìm thấy thông tin học sinh! Vui lòng kiểm tra lại!",
                    };
                    return View(model);
                }

                ThongTinHocSinhv3 thongTinBangDiem_HocSinh = new ThongTinHocSinhv3
                {
                    MaHocSinh = idhs,
                    Lop = hocSinh.Lop,
                    TenHocSinh = hocSinh.HoTen,
                    MaTruong = hocSinh.MaTruong.MaTruong
                };

                //Có thể sau khi giảm mã mà vẫn không tìm thấy thông tin kỳ thi thì gửi thông tin đến trang làm bài
                //Không có thông tin kỳ thi thì redirect về trang danh sách kỳ thi
                tblKyKT kt = _uow.GetObjectByKey<tblKyKT>(_makykt.ToInt32());
                if (kt == null)
                {
                    LamBaiV3Model model = new LamBaiV3Model
                    {
                        EncryptionResult = EncryptionResult.Error,
                        Message = "Không tìm thấy thông tin kỳ kiểm tra! Vui lòng kiểm tra lại!",
                        DataFound = DataFound.NotFound,
                        ThongTinHocSinhv3 = new ThongTinHocSinhv3
                        {
                            MaHocSinh = _idhs,
                            Lop = lop
                        }
                    };
                    return View(model);
                }

                ThongTinKyThiv3 thongTinKyThi = new ThongTinKyThiv3
                {
                    MaKyKT = makykt,
                    TenKyKT = kt.TenKyKT,
                    TongSoCauHoi = kt.TongSoCauHoi,
                    ThoiGianLamBai = kt.ThoiGianLamBai,
                    HeSo = kt.HeSo,
                    HienThiDiem = kt.HienThiDiem,
                    TronTL = kt.TronTL,
                    LuaChonPhanLoaiCauHoi = kt.LuaChonPhanLoaiCauHoi
                };

                LamBaiV3Model _model = new LamBaiV3Model
                {
                    EncryptionResult = EncryptionResult.Success,
                    DataFound = DataFound.Found,
                    ThongTinHocSinhv3 = thongTinBangDiem_HocSinh,
                    ThongTinKyThiv3 = thongTinKyThi,
                };
                return View(_model);
            }
            catch (Exception ex)
            {
                //Nếu giải mã không thành công thì redirect về trang danh sách kỳ thi
                return RedirectToAction("DsKyThi", "Home");

            }
        }
        [CustomAuth("hs")]
        public ActionResult _getThongTinBtnCauHoi(LamBaiV3Model model)
        {
            model.ThongTinBangDiemv3 = new ThongTinBangDiemv3();
            ModelState.Clear();
            return PartialView("_getThongTinBtnCauHoi", model);
        }

        [CustomAuth("hs")]
        public PartialViewResult _getThongTinBangDiem(LamBaiV3Model model)
        {
            ThongTinBangDiemv3 thongTinBangDiem = new ThongTinBangDiemv3();
            
            int soLanLamBai = 0;//Lưu trữ số lần làm bài của học sinh đối với bài làm hệ số 0 - nhằm xác định xem học sinh làm bài ôn tập được bao nhiêu lần
            #region Khởi tạo biến và kiểm tra giải mã
            string decryptedMaKyKT, decryptedIdHS;
            //Khởi tạo Model thông tin bảng điểm mới

            decryptedMaKyKT = model.ThongTinKyThiv3.MaKyKT.Decrypt();
            decryptedIdHS = model.ThongTinHocSinhv3.MaHocSinh.Decrypt();
            if (string.IsNullOrWhiteSpace(decryptedMaKyKT) || string.IsNullOrWhiteSpace(decryptedIdHS))
            {
                thongTinBangDiem.EncryptionResult = EncryptionResult.Error;
                thongTinBangDiem.DataFound = DataFound.Error;
                thongTinBangDiem.Message = "Lấy bảng điểm từ mã kỳ thi hoặc mã học sinh không hợp lệ! Vui lòng kiểm tra lại!";
                return PartialView("_getThongTinBangDiem",thongTinBangDiem);
            }
            #endregion

            //Xử lý lấy bảng điểm từ DB
            tblBangDiem bangdiem = _uow.FindObject<tblBangDiem>(CriteriaOperator.Parse("MaKyKT=? AND HocSinh=?", decryptedMaKyKT, decryptedIdHS));
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(decryptedMaKyKT.ToInt32());

            //Nếu bảng điểm đã có và nó chưa được hoàn thành
            //Đã có bài làm chi tiết, cần lấy lại bảng điểm chi tiết
            //Dù cho là bài làm hệ số 0
            if (bangdiem!=null)
            {
                //Lấy lại thông tin bảng điểm cũ
                thongTinBangDiem.MaBangDiem = bangdiem.MaBangDiem.ToString();
                thongTinBangDiem.Diem = bangdiem.Diem;
                thongTinBangDiem.ThoiGianConLai = bangdiem.ThoiGianConLai;
                thongTinBangDiem.TenMayTinh = bangdiem.TenMayTinh;
                thongTinBangDiem.SoLanLamBai = bangdiem.SoLanLamBai;
                thongTinBangDiem.DaHoanThanh = bangdiem.DaHoanThanh;

                //Khi chưa hoàn thành bảng điểm buộc lấy lại thông tin bảng điểm chi tiết
                //Cho dù là bảng điểm hệ số 0
                if (!bangdiem.DaHoanThanh)
                {
                    #region Khởi tạo lại chi tiết bảng điểm từ các dữ liệu cũ
                    //Khởi tạo lại chi tiết bảng điểm từ các dữ liệu cũ
                    thongTinBangDiem.ChiTietBangDiemv3 = bangdiem.tblChiTietBangDiems.Select(x => new ThongTinChiTietBangDiemv3
                    {
                        Id = x.Id,
                        MaCauHoi = x.MaCauHoi.Id,
                        HoanThanh = x.HoanThanh,
                        DapAnHocSinhChon = x.DapAnHocSinhChon,
                        DapAnTrongCauHoi_bak = "^_^",
                        DiemChiTiet = x.DiemChiTiet,
                        NhanXetCuaGV = x.NhanXetCuaGV,
                        quizType = x.quizType,
                        CauHoi = x.MaCauHoi.CastTo<CauHoiViewModel>(),
                    }).OrderBy(x=>x.Id).ToList(); //Đã có chi tiết bảng điểm từ bảng điểm cũ
                    int i = 0;
                    thongTinBangDiem.ChiTietBangDiemv3.ForEach((x) =>
                    {
                        x.CauHoi.STT = ++i;
                        x.CauHoi.chiTietBangDiemId = x.chiTietBangDiemId;
                        x.CauHoi.DapAnHocSinhChon = x.DapAnHocSinhChon;
                        x.CauHoi.NoiDungPicPath = Setting.GetImagePath+ (x.CauHoi.NoiDungPicPath==null? "NoImage.png" : x.CauHoi.NoiDungPicPath);
                        x.CauHoi.DapAn = x.CauHoi.DapAn.Encrypt();
                    });
                    #endregion
                }
                //Nếu bảng điểm đã hoàn thành và hệ số là 0 thì cần reset lại để học sinh tiếp tục ôn tập
                else 
                {
                    if (bangdiem.DaHoanThanh && bangdiem.MaKyKT.HeSo == 0)
                    { //Chỉ cần xóa chi tiết bảng điểm
                        string strSQL = $"Delete tblChiTietBangDiem where MaBangDiem={bangdiem.MaBangDiem}; Update tblBangDiem Set SoLanLamBai={++bangdiem.SoLanLamBai}, DaHoanThanh=0, ThoiGianConLai ={kyKT.ThoiGianLamBai} Where MaBangDiem={bangdiem.MaBangDiem}";
                        bangdiem.ThoiGianConLai = kyKT.ThoiGianLamBai;
                        _uow.ExecuteNonQuery(strSQL);
                    }
                    else if (bangdiem.DaHoanThanh && bangdiem.MaKyKT.HeSo != 0)
                    {
                        //Xử lý để chuyển sang xem bài làm
                        thongTinBangDiem.DataFound = DataFound.Error;
                        thongTinBangDiem.Message = "Bài làm đã hoàn thành! Hãy xem lại bài làm!";
                    }
                }
            }


            //Chưa có bảng điểm, tiến hành xử lý tạo bảng điểm mới!
            if (bangdiem == null)
            {
                tblHocSinh hocSinh = _uow.GetObjectByKey<tblHocSinh>(decryptedIdHS.ToInt32());
                bangdiem = new tblBangDiem(_uow)
                {
                    DaHoanThanh = false,
                    Diem = -1,
                    HocSinh = hocSinh,
                    MaKyKT = kyKT,
                    ThoiGianConLai = kyKT.ThoiGianLamBai, // Sử dụng biến đã lấy kết quả
                    TenMayTinh = "TM-Thuận",
                    SoLanLamBai = 0
                };
                bangdiem.Save();
            }
            //Khởi tạo thông tin bảng điểm mới
            thongTinBangDiem.MaBangDiem = bangdiem.MaBangDiem.ToString();
            thongTinBangDiem.Diem = bangdiem.Diem;
            thongTinBangDiem.ThoiGianConLai = bangdiem.ThoiGianConLai;
            thongTinBangDiem.TenMayTinh = bangdiem.TenMayTinh;
            thongTinBangDiem.SoLanLamBai = bangdiem.SoLanLamBai;
            thongTinBangDiem.DaHoanThanh = bangdiem.DaHoanThanh;
            
            if(thongTinBangDiem.ChiTietBangDiemv3.Count==0)
            {
                //Khởi tạo chi tiết bảng điểm mới cho 2 trường hợp
                //1. Là bài làm mới
                //2. Là bài làm ôn tập
                thongTinBangDiem.ChiTietBangDiemv3= taoChiTietBangDiem(thongTinBangDiem.MaBangDiem, kyKT);
            }
            model.ThongTinBangDiemv3 = thongTinBangDiem;
            model.ThongTinHocSinhv3 = new ThongTinHocSinhv3();
            ModelState.Clear();
            return PartialView("_getThongTinBangDiem", model);
        }
        private DSCauHoi getCauHoiTuAPI(tblKyKT kyKT)
        {
            var cauController = new CauHoiController
            {
                Request = new HttpRequestMessage()
            };
            cauController.Request.Properties[System.Web.Http.Hosting.HttpPropertyKeys.HttpConfigurationKey] = new System.Web.Http.HttpConfiguration();
            var responseMessage = cauController.GetForLamBaiv3(kyKT, new DevExtreme.AspNet.Mvc.DataSourceLoadOptions());
            var cauhoifromResponse = responseMessage.Content.ReadAsStringAsync().Result;
            DSCauHoi cauhois = JsonConvert.DeserializeObject<DSCauHoi>(cauhoifromResponse);
            return cauhois;
        }
        private List<ThongTinChiTietBangDiemv3> taoChiTietBangDiem(string mabangdiem, tblKyKT kyKT)
        {
            //Lấy danh sách câu hỏi từ API
            var dsCauHoi = getCauHoiTuAPI(_uow.GetObjectByKey<tblKyKT>(kyKT.MaKyKT.ToInt32()));

            List<string> dapAns, nhomTraLoi, dapAnGhepNoi, result;

            List<ThongTinChiTietBangDiemv3> chiTietBangDiem = new List<ThongTinChiTietBangDiemv3>();
            string strSQL = "INSERT INTO tblChiTietBangDiem(MaBangDiem, MaCauHoi, quizType, DapAnTrongCauHoi_bak, DapAnHocSinhChon, HoanThanh, MaKyKT) ";
            strSQL += "VALUES ";
            //Chạy lệnh SQL để thêm dữ liệu vào bảng chi tiết bảng điểm
            foreach (CauHoiViewModel cauHoi in dsCauHoi.data)
            {//Chạy theo từng dòng dữ liệu
                if (cauHoi.Id == 0) continue;
                string dapAn = cauHoi.DapAn.Decrypt().Split('♀')[0];
                switch(cauHoi.quizType)
                {
                    case (short)QuizType.MotLuaChon:
                        //Câu hỏi 1 lựa chọn thì nó sẽ có dạng TraLoi1
                        //Như vậy lấy giá trị của property TraLoi1 thay thế vào dapAn
                        dapAn = cauHoi.GetType().GetProperty(dapAn).GetValue(cauHoi).ToString();
                        break;
                    case (short)QuizType.NhieuLuaChon:
                        //Câu hỏi nhiều lựa chọn thì nó sẽ có dạng TraLoi1╥TraLoi2╥TraLoi3
                        dapAns = new List<string>();
                        dapAns = dapAn.Split('╥').ToList();
                        dapAn = "";
                        foreach (string item in dapAns)
                        {
                            dapAn += cauHoi.GetType().GetProperty(item).GetValue(cauHoi).ToString()+"╥";
                        }
                        dapAn = dapAn.Left(-1);
                        break;
                    case (short)QuizType.GhepNoi:
                        //Câu hỏi ghép nối thì nó sẽ có dạng TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8
                        nhomTraLoi = new List<string>();
                        nhomTraLoi = dapAn.Split('ß').ToList();
                        result = new List<string>();
                        foreach(string item in nhomTraLoi)
                        {
                            dapAnGhepNoi = new List<string>();
                            dapAnGhepNoi = item.Split('╥').ToList();
                            foreach(string item1 in dapAnGhepNoi)
                            {
                                result.Add(cauHoi.GetType().GetProperty(item1).GetValue(cauHoi).ToString());
                            }
                            dapAn += string.Join("╥", result) + "ß";
                        }
                        dapAn = dapAn.Left(-1);
                        break;
                    case (short)QuizType.SapXep:
                    case (short)QuizType.DragWord:
                        //Câu hỏi sắp xếp thì nó sẽ có dạng TraLoi1ßTraLoi2ßTraLoi3ßTraLoi4
                        //Câu hỏi điền khuyết thì nó sẽ có dạng TraLoi1ßTraLoi2ßTraLoi3
                        dapAns = new List<string>();
                        dapAns = dapAn.Split('ß').ToList();
                        dapAn = "";
                        foreach (string item in dapAns)
                        {
                            dapAn += cauHoi.GetType().GetProperty(item).GetValue(cauHoi).ToString() + "ß";
                        }
                        dapAn = dapAn.Left(-1);
                        break;
                    case (short)QuizType.TuLuan:
                        //Câu hỏi tự luận thì nó sẽ có dạng .xlsx hoặc .pptx hoặc Link 
                        //Như vậy đáp án như nào thì giữ nguyên
                        break;
                    case (short)QuizType.TrueFalse:
                        //Câu hỏi truefalse thì nó sẽ có dạng TraLoi1ßTraLoi2ßTraLoi3╥1ß0ß0
                        nhomTraLoi = new List<string>();
                        nhomTraLoi = dapAn.Split('╥').ToList();
                        dapAn = "";
                        foreach (string item in nhomTraLoi)
                        {
                            result = new List<string>();
                            dapAnGhepNoi = new List<string>();
                            dapAnGhepNoi = item.Split('ß').ToList();
                            foreach (string item1 in dapAnGhepNoi)
                            {
                                bool isNumber = int.TryParse(item1, out int resultNum);
                                if (isNumber)
                                    result.Add(resultNum.ToString());
                                else
                                    result.Add(cauHoi.GetType().GetProperty(item1).GetValue(cauHoi).ToString());
                            }
                            dapAn += string.Join("ß", result) + "╥";
                        }
                        dapAn = dapAn.Left(-1);
                        break;
                    default:
                        dapAn = "Không xác định";
                        break;
                }
                strSQL += $"({mabangdiem}, {cauHoi.Id}, {cauHoi.quizType}, N'{dapAn}', N'@@Chưa trả lời', 0, {kyKT.MaKyKT}), ";
            }
            //Thực hiện câu lệnh insert vào bảng chi tiết bảng điểm
            //Để tạo ra thông tin chi tiết bảng điểm
            strSQL = strSQL.Left(-2);
            _uow.ExecuteNonQuery(strSQL);

            //Đã tạo ra ds bảng điểm chi tiết trong DB
            //Lấy lại danh sách bảng điểm chi tiết từ DB
            //Tái tạo lại danh sách bảng điểm chi tiết
            List<tblChiTietBangDiem> listChiTiet = _uow.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem.MaBangDiem == mabangdiem.ToInt32()).ToList();
            //int i = 0;
            listChiTiet.ForEach((x) =>
            {
                //Lấy thông tin câu hỏi từ data đã có của API
                //Gán chiTietBangDiemId cho câu hỏi để sử dụng ở View
                CauHoiViewModel cauHoi = dsCauHoi.data.FirstOrDefault(c => c.Id == x.MaCauHoi.Id);
                cauHoi.chiTietBangDiemId = x.Id;
                cauHoi.DapAn = cauHoi.DapAn.Encrypt();

                chiTietBangDiem.Add(new ThongTinChiTietBangDiemv3
                {
                    Id = x.Id,
                    MaCauHoi = x.MaCauHoi.Id,
                    DapAnHocSinhChon = x.DapAnHocSinhChon,
                    quizType = x.quizType,
                    CauHoi = cauHoi,
                });
            });

            return chiTietBangDiem;
        }
    }
    public class LamBaiV3Model
    {
        public EncryptionResult EncryptionResult { get; set; } = EncryptionResult.Success;
        public DataFound DataFound { get; set; } = DataFound.Found;
        public string Message { get; set; } = string.Empty;
        public ThongTinHocSinhv3 ThongTinHocSinhv3 { get; set; } = new ThongTinHocSinhv3();
        public ThongTinKyThiv3 ThongTinKyThiv3 { get; set; }= new ThongTinKyThiv3();
        public ThongTinBangDiemv3 ThongTinBangDiemv3 { get; set; } = new ThongTinBangDiemv3();
    }
    public class ThongTinHocSinhv3
    {
        public string MaHocSinh { get; set; }
        public string TenHocSinh { get; set; } = string.Empty;
        public string Lop { get; set; }
        public string MaTruong { get; set; } = string.Empty;
    }
    public class ThongTinKyThiv3
    {
        public string MaKyKT { get; set; }
        public string TenKyKT { get; set; }
        public int TongSoCauHoi { get; set; }
        public int ThoiGianLamBai { get; set; } = 900;
        public int HeSo { get; set; } = 0;
        public bool HienThiDiem { get; set; } = false;
        public bool TronTL { get; set; } = true;
        public string LuaChonPhanLoaiCauHoi { get;set; }
    }
    public class ThongTinBangDiemv3
    {
        public string MaBangDiem { get; set; } = string.Empty;
        public double Diem { get; set; } = 0;
        public int ThoiGianConLai { get; set; } = 0;
        public string TenMayTinh { get; set; } = string.Empty;
        public int SoLanLamBai { get; set; } = 0;
        public bool DaHoanThanh { get; set; } = false;
        public EncryptionResult EncryptionResult { get; set; } = EncryptionResult.Success;
        public DataFound DataFound { get; set; } = DataFound.Found;
        public string Message { get; set; } = string.Empty;
        public List<ThongTinChiTietBangDiemv3> ChiTietBangDiemv3 { get; set; } = new List<ThongTinChiTietBangDiemv3>();
    }
    public class ThongTinChiTietBangDiemv3
    {
        /// <summary>
        /// Mã chi tiết bảng điểm
        /// </summary>
        public int Id { get; set; } = 0;
        public int chiTietBangDiemId
        {
            get { return Id; }
        }
        public int MaCauHoi { get; set; } = 0;
        public CauHoiViewModel CauHoi { get; set; } = new CauHoiViewModel();
        public short quizType { get; set; } = 0;
        public string DapAnHocSinhChon { get; set; } = "@@Chưa trả lời";
        /// <summary>
        /// Hoàn thành (biến này để lưu trữ việc câu trả lời đó đúng hay sai - đúng là 1 sai là 0)
        ///</summary>
        public bool HoanThanh { get; set; } = false;
        public string DapAnTrongCauHoi_bak { get; set; } = "^_^";
        public double? DiemChiTiet { get; set; } = null;
        public string NhanXetCuaGV { get; set; } = "Không có nhận xét";
    }
    public class CauHoi_KyThi
    {
        public CauHoiViewModel cauHoi { get; set; } = new CauHoiViewModel();
        public ThongTinKyThiv3 kyThiv3 { get; set; } = new ThongTinKyThiv3();
    }
}