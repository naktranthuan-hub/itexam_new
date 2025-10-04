using DevExpress.Data.Filtering;
using DevExpress.Xpo;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers
{
    [CustomAuth("hs")]
    public class LamBaiController : Controller
    {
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
        public bool LuuBangDiem(Single diem)
        {
            tblBangDiem bangDiem = _uow.GetObjectByKey<tblBangDiem>(AuthHelper.GetLoggedInUserInfo().mabangdiem);
            bangDiem.DaHoanThanh = true;
            if (bangDiem.MaKyKT.HeSo >= 2)
                diem = (Single)Decimal.Round((decimal)diem, 1, MidpointRounding.AwayFromZero);
            if (bangDiem.MaKyKT.HeSo == 1)
                diem = (Single)Decimal.Round((decimal)diem, 0, MidpointRounding.AwayFromZero);
            bangDiem.Diem = diem;
            bangDiem.Save();
            _uow.CommitChanges();
            return true;
        }

        /// <summary>
        /// View nhỏ của popup trong trang
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        public ActionResult popThongBaoNopBai()
        {
            return PartialView();
        }
        /// <summary>
        /// Biến kết quả chung cho phần lấy danh sách câu hỏi.
        /// Toàn bộ câu hỏi được chứa trong này
        /// </summary>
        //static List<CauHoiViewModel> result;
        ///<summary>
        ///Hiển thị nội dung của trang làm bài của học sinh
        ///Nơi đây là nơi xử lý lấy câu hỏi từ database
        ///</summary>
        // GET: LamBai
        public ActionResult Index(string makykt, string idhs, string lop)
        {
            System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();
            int _makykt = 0;
            SetLockLamBai(false);
            ketqua = new Dictionary<string, string>();
            if (makykt == null) return RedirectToAction("DsKyThi", "Home");
            _makykt = AuthHelper.GetLoggedInUserInfo().makykt = makykt.Decrypt().ToInt16();
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(_makykt);
            //Có các trường hợp như sau:
            //1: Đây là lần đầu tiên học sinh bấm vào làm bài (nghĩa là chưa có thông tin về bảng điểm)
            //-----giải quyết: tạo bảng điểm cho học sinh và bảng chi tiết bảng điểm
            //-----bộ câu hỏi sẽ được lấy từ API controller
            //2: Học sinh đã vào làm bài tiếp theo vì sự cố
            //-----giải quyết: tiến hành vào lại bài làm
            //-----lấy toàn bộ thông tin bài làm trong bảng chi tiết bảng điểm để hiển thị

            int mahocsinh = idhs.Decrypt().ToInt16();
            //Lấy bảng điểm trước để biết được mã bảng điểm nhầm xử lý cho chính xác
            //Sau đó tiến hành kiểm tra kỳ thi có phải là ôn tập hay không

            tblBangDiem bangdiem = _uow.FindObject<tblBangDiem>(CriteriaOperator.Parse("MaKyKT=? AND HocSinh=?", _makykt, mahocsinh));
            int solanlambai = 0; ///lưu trữ số lần làm bài của học sinh

            //Nếu là ôn tập thị hệ số là 0
            if (kyKT.HeSo == 0 && bangdiem != null)//Khi hệ số bằng không thì reset tất cả bảng điểm và chi tiết bài làm
            {
                //string strSQL = $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'@@Chưa trả lời', HoanThanh='false' WHERE MaBangDiem={bangdiem.MaBangDiem}";
                string strSQL = $"Delete tblChiTietBangDiem where MaBangDiem={bangdiem.MaBangDiem}";
                _uow.ExecuteNonQuery(strSQL);
                //strSQL = $"Update tblBangDiem set Diem=-1,DaHoanThanh='false',ThoiGianConLai={kyKT.ThoiGianLamBai} WHERE MaBangDiem={bangdiem.MaBangDiem}";
                strSQL = $"Delete tblBangDiem where MaBangDiem={bangdiem.MaBangDiem}";
                solanlambai = bangdiem.SoLanLamBai;
                _uow.ExecuteNonQuery(strSQL);
                bangdiem = null;
            }

            DSCauHoi dsCauHoi = new DSCauHoi();
            dsCauHoi = GetCauHoi(_makykt, lop);//Lấy danh sách câu hỏi từ hệ thống
            //Xử lý kiểm tra tổng số câu hỏi
            if (dsCauHoi.data.Count >= kyKT.TongSoCauHoi)
            {
                #region Lấy dữ liệu PC name
                string pcName = "";
                try
                {
                    string hostName = TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time")).ToString();
                    pcName = hostName;
                }
                catch
                {
                    pcName = "Thiết bị di động";
                }
                #endregion
                if (bangdiem == null)
                {//Lần đầu học sinh vào làm bài kiểm tra
                 //Tạo mới bảng điểm
                    bangdiem = new tblBangDiem(_uow)
                    {
                        DaHoanThanh = false,
                        Diem = -1,
                        HocSinh = _uow.GetObjectByKey<tblHocSinh>(mahocsinh),
                        MaKyKT = kyKT,
                        ThoiGianConLai = kyKT.ThoiGianLamBai,
                        TenMayTinh = pcName,
                        SoLanLamBai = solanlambai
                    };
                    bangdiem.Save();//Có trường hợp 2 bạn save cùng lúc nội dung câu hỏi được gắp đôi lên trong bảng Chi tiết câu hỏi
                    _uow.CommitChanges();
                    //_uow.CommitTransaction();
                    //dsCauHoi=GetCauHoi(_makykt);//Lấy nội dung câu hỏi
                    //Trước khi lưu tiến hành xử lý lấy lại số câu hỏi đúng để tránh lỗi trên
                    dsCauHoi.data = dsCauHoi.data.Take(kyKT.TongSoCauHoi).ToList();//Bổ sung ngày 24/11
                                                                                   //Tiến hành lưu nội dung câu hỏi vào trong bảng chi tiết bảng điểm

                    //Lưu câu hỏi vào bảng chi tiết câu hỏi để xử lý sau cho nhanh
                    SaveCauHoiToChiTietBangDiemV2(dsCauHoi.data, bangdiem);
                    //Đã tạo xong chi tiết bảng điểm cho học sinh
                }
                else //Nếu bảng điểm đã có tiến hành lấy thông tin của chi tiết câu hỏi để hiển thị
                {
                    //Danh sách câu hỏi trong bảng chi tiết bảng điểm
                    //Dùng để hiển thị lại thông tin của bài làm dang dở của học sinh
                    dsCauHoi.data = TaoDSCauHoi(bangdiem);
                }
                if (bangdiem.DaHoanThanh == true) return RedirectToAction("Index", "XemBaiLam", new { makykt = makykt });
                if (GetLockLamBai() == true) return RedirectToAction("Index", "XemBaiLam", new { makykt = makykt });
                AuthHelper.GetLoggedInUserInfo().mabangdiem = bangdiem.MaBangDiem;//Chuyển mã bảng điểm vào dữ liệu của Session
                AuthHelper.GetLoggedInUserInfo().hesoBaiKiemTra = kyKT.HeSo;
                AuthHelper.GetLoggedInUserInfo().tenKyKT = kyKT.TenKyKT;
                //Nếu không chuyển thì sẽ bị tình trạng lỗi bài làm người này mang chấm cho người khác
                //Xử lý thêm chiTietBangDiemId vào biến dsCauHoi.data
                var chiTietBangDiem = _uow.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem == bangdiem).Select(x => x.Id).ToList();
                for (int i = 0; i < dsCauHoi.data.Count(); i++)
                {
                    dsCauHoi.data[i].chiTietBangDiemId = chiTietBangDiem[i];
                }
                //Trộn câu trả lời nếu có
                #region Xử lý trộn câu trả lời
                if (kyKT.TronTL)
                {
                    List<CauHoiViewModel> cauhois = new List<CauHoiViewModel>();
                    Random rnd = new Random();
                    foreach (CauHoiViewModel cauHoi in dsCauHoi.data)
                    {
                        //Biến dùng để thay đổi vị trí câu trả lời
                        //Không cần quan tâm tới câu trả lời thay đổi thì không kiểm tra được đúng sai
                        //vì khi kiểm tra đúng sai là sẽ kiểm tra trên DB

                        //Lấy random câu trả lời
                        List<string> tl = new List<string>();

                        if (cauHoi.quizType == (int)QuizType.GhepNoi)
                        {
                            tl = new List<string> { cauHoi.TraLoi5, cauHoi.TraLoi6, cauHoi.TraLoi7, cauHoi.TraLoi8 };
                        }
                        else if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                        {
                            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi2, cauHoi.TraLoi3, cauHoi.TraLoi4 };
                        }
                        else if (cauHoi.quizType == (int)QuizType.NhieuLuaChon || cauHoi.quizType == (int)QuizType.SapXep)
                        {
                            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi3, cauHoi.TraLoi2, cauHoi.TraLoi4 };
                            if (cauHoi.TraLoi5 != null) tl.Add(cauHoi.TraLoi5);
                            if (cauHoi.TraLoi6 != null) tl.Add(cauHoi.TraLoi6);
                            if (cauHoi.TraLoi7 != null) tl.Add(cauHoi.TraLoi7);
                            if (cauHoi.TraLoi8 != null) tl.Add(cauHoi.TraLoi8);
                        }
                        List<string> tlSauKhiDoi = new List<string>();
                        List<string> tlPic = new List<string> { cauHoi.TraLoi1PicPath, cauHoi.TraLoi3PicPath, cauHoi.TraLoi2PicPath, cauHoi.TraLoi4PicPath };
                        List<string> tlPicSauKhiDoi = new List<string>();
                        while (tl.Count > 0)
                        {
                            int index = rnd.Next(0, tl.Count);
                            tlSauKhiDoi.Add(tl[index]);
                            tl.RemoveAt(index);
                            if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                            {
                                tlPicSauKhiDoi.Add(tlPic[index]);
                                tlPic.RemoveAt(index);
                            }
                        }
                        //Gán lại câu trả lời

                        if (cauHoi.quizType == (int)QuizType.NhieuLuaChon || cauHoi.quizType == (int)QuizType.SapXep)
                        {
                            cauHoi.TraLoi1 = tlSauKhiDoi[0];
                            cauHoi.TraLoi2 = tlSauKhiDoi[1];
                            cauHoi.TraLoi3 = tlSauKhiDoi[2];
                            cauHoi.TraLoi4 = tlSauKhiDoi[3];
                            if (cauHoi.TraLoi5 != null) cauHoi.TraLoi5 = tlSauKhiDoi[4];
                            if (cauHoi.TraLoi6 != null) cauHoi.TraLoi6 = tlSauKhiDoi[5];
                            if (cauHoi.TraLoi7 != null) cauHoi.TraLoi7 = tlSauKhiDoi[6];
                            if (cauHoi.TraLoi8 != null) cauHoi.TraLoi8 = tlSauKhiDoi[7];
                        }
                        else if (cauHoi.quizType == (int)QuizType.GhepNoi)
                        {
                            cauHoi.TraLoi1 = cauHoi.TraLoi1;
                            cauHoi.TraLoi2 = cauHoi.TraLoi2;
                            cauHoi.TraLoi3 = cauHoi.TraLoi3;
                            cauHoi.TraLoi4 = cauHoi.TraLoi4;
                            cauHoi.TraLoi5 = tlSauKhiDoi[0];
                            cauHoi.TraLoi6 = tlSauKhiDoi[1];
                            cauHoi.TraLoi7 = tlSauKhiDoi[2];
                            cauHoi.TraLoi8 = tlSauKhiDoi[3];
                        }
                        if (cauHoi.quizType == (int)QuizType.MotLuaChon)
                        {
                            cauHoi.TraLoi1 = tlSauKhiDoi[0];
                            cauHoi.TraLoi2 = tlSauKhiDoi[1];
                            cauHoi.TraLoi3 = tlSauKhiDoi[2];
                            cauHoi.TraLoi4 = tlSauKhiDoi[3];
                            cauHoi.TraLoi1PicPath = tlPicSauKhiDoi[0];
                            cauHoi.TraLoi2PicPath = tlPicSauKhiDoi[1];
                            cauHoi.TraLoi3PicPath = tlPicSauKhiDoi[2];
                            cauHoi.TraLoi4PicPath = tlPicSauKhiDoi[3];
                        }
                        else
                        {
                            cauHoi.TraLoi1PicPath = cauHoi.TraLoi2PicPath = cauHoi.TraLoi3PicPath = cauHoi.TraLoi4PicPath = null;
                        }
                        cauhois.Add(cauHoi);
                    }
                    dsCauHoi.data = cauhois;
                }
                #endregion
                stopwatch.Stop();
                ViewBag.thoigianchay = (stopwatch.ElapsedMilliseconds);
                return View(dsCauHoi.data);
            }
            else
            {
                string thongbao = "";
                //Phân tách số lượng từng loại câu hỏi từ kỳ kiểm tra
                string[] soLuongCauHoi = kyKT.LuaChonPhanLoaiCauHoi.Split(',');

                //Biến lưu trữ số lượng câu hỏi từng loại từ bộ câu hỏi vừa được lấy
                Dictionary<string, int> dic = new Dictionary<string, int>();
                for (int i = 1; i <= 6; i++)
                {
                    dic.Add(i.ToString(), dsCauHoi.data.Where(x => x.quizType == i).Count());
                }
                //Bắt đầu kiểm tra số lượng từ cấu hình của kỳ kiểm tra so với số lượng từ bộ câu hỏi vừa được lấy
                foreach (string s in soLuongCauHoi)
                {
                    string qType = s.Split(':')[0];
                    short qSoLuong = (short)s.Split(':')[1].ToInt16();
                    if (qSoLuong > dic[qType])
                    {
                        string _qtype = qType == "1" ? "một lựa chọn" : qType == "2" ? "nhiều lựa chọn" : qType == "3" ? "ghép nối" : qType == "4" ? "sắp xếp" : qType == "5" ? "tự luận" : qType == "6" ? "kéo thả" : "khác";
                        thongbao += $"Câu hỏi {_qtype} thiếu {qSoLuong - dic[qType]} câu; ";
                    }
                }

                //kdslch không đủ số lượng câu hỏi thì trả về view danh sách kỳ thi với thông báo là không đủ số lượng câu hỏi
                BagError error = new BagError { _error = true, _message = thongbao };
                return RedirectToAction("DsKyThi", "Home", error);
            }
        }
        /// <summary>
        /// Lấy chi tiết bảng chi tiết bảng điểm từ db cho View xử lý phục hồi bài làm của học sinh
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public JsonResult GetChiTietBangDiemAjax()
        {
            int makykt = AuthHelper.GetLoggedInUserInfo().makykt;
            int mabangdiem = AuthHelper.GetLoggedInUserInfo().mabangdiem;
            object r = GetChiTietBangDiem(mabangdiem, makykt);
            //object r = GetChiTietBangDiem(AuthHelper.GetLoggedInUserInfo().mabangdiem, false);
            return Json(r, JsonRequestBehavior.AllowGet);
        }
        /// <summary>
        /// Xử lý view nội dung câu hỏi
        /// <br>Xử lý toàn bộ các câu hỏi trong cùng 1 view</br>
        /// </summary>
        /// <param name="makykt"></param>
        /// <returns>partialView NoiDung1CauHoi</returns>
        public PartialViewResult partNoiDung1CauHoi(CauHoiViewModel model)
        {
            return PartialView(model);
        }
        /// <summary>
        /// Partial View xử lý cụm số thứ tự
        /// </summary>
        /// <param name="makykt"></param>
        /// <returns></returns>
        public PartialViewResult partSttCauHoi(string makykt)
        {//Cần tổng số câu hỏi cần tạo button
            int _makykt = -1;
            try
            {
                _makykt = int.Parse(makykt.Decrypt());
            }
            catch
            {
                return PartialView("Không tìm thấy kỳ kiểm tra trên");
            }
            var kykt = _uow.Query<tblKyKT>().Where(x => x.MaKyKT == _makykt).SingleOrDefault();
            if (kykt == null) return PartialView("Không tìm thấy kỳ kiểm tra trên");

            //Sau này khi làm xong phải thay đổi thành MAX
            int tongSoCauHoiCanLay = kykt.TongSoCauHoi;
            int thoigian = Math.Min(kykt.ThoiGianLamBai, _uow.Query<tblBangDiem>().Single(x => x.MaBangDiem == AuthHelper.GetLoggedInUserInfo().mabangdiem).ThoiGianConLai);
            ThongTinKyKT thongTin = new ThongTinKyKT()
            {
                ThoiGianLamBai = thoigian,
                TongSoCauHoi = tongSoCauHoiCanLay,
                MaBangDiem = AuthHelper.GetLoggedInUserInfo().mabangdiem
            };
            return PartialView(thongTin);
        }

        /// <summary>
        /// Lấy dữ liệu câu hỏi từ bảng câu hỏi get từ API ở Câu hỏi controller
        /// </summary>
        /// <param name="makykt"></param>
        /// <returns></returns>
        private DSCauHoi GetCauHoi(int makykt, string lop)
        {
            //string urL = Request.Url.OriginalString;
            //urL = urL.Substring(0, urL.Length - Request.Url.PathAndQuery.Length);
            //urL = urL + "/api/cauhoi/get?makykt="+makykt;

            var cauController = new CauHoiController
            {
                Request = new HttpRequestMessage()
            };
            cauController.Request.Properties[System.Web.Http.Hosting.HttpPropertyKeys.HttpConfigurationKey] = new System.Web.Http.HttpConfiguration();
            var responseMessage = cauController.Get(makykt, lop, new DevExtreme.AspNet.Mvc.DataSourceLoadOptions());
            var cauhoifromResponse = responseMessage.Content.ReadAsStringAsync().Result;
            DSCauHoi cauhois = JsonConvert.DeserializeObject<DSCauHoi>(cauhoifromResponse);
            return cauhois;
            #region old code
            //dynamic cauhois = Newtonsoft.Json.JsonConvert.DeserializeObject(cauhoifromResponse);
            //result = new List<CauHoiViewModel>();
            //foreach (var s in cauhois["data"])
            //{
            //    CauHoiViewModel c = new CauHoiViewModel();
            //    foreach (var f in c.GetType().GetProperties())
            //    {
            //        string proName = f.Name;
            //        string v = s[proName].Value == null ? null : s[proName].Value.ToString();
            //        if (f.PropertyType == typeof(Int32))
            //        {
            //            c.GetType().GetProperty(proName).SetValue(c, v.ToInt32());
            //            continue;
            //        }
            //        else if(f.PropertyType == typeof(QuizType))
            //        {
            //            c.GetType().GetProperty(proName).SetValue(c, CauHoiViewModel.ToQuizType(v));
            //            continue;
            //        }    
            //        c.GetType().GetProperty(proName).SetValue(c, v);
            //    }
            //    result.Add(c);
            //}
            //return result;
            #endregion
        }
        /// <summary>
        /// Lấy chi tiết bảng điểm cho GetChiTietBangDiemAjax, phục vụ cho việc phục hồi bài làm của học sinh
        /// </summary>
        /// <param name="mabangdiem"></param>
        /// <param name="makykt"></param>
        /// <returns></returns>
        private object GetChiTietBangDiem(int mabangdiem, int makykt)
        {
            List<ChiTietBangDiem> rs = new XPQuery<tblChiTietBangDiem>(_uow)
                .Where(x => x.MaBangDiem.MaBangDiem == mabangdiem && x.MaKyKT == makykt)
                .Select(x => new ChiTietBangDiem()
                {
                    //Đáp án lưu vào DB là TRALOI1 nhưng khi chuyển qua View thì phải lấy nội dung của TRALOI1 là gì
                    //vì khi đó ở View chỉ có thể biết được nội dung là gì thôi
                    DapAnHocSinhChon = x.DapAnHocSinhChon,
                    HoanThanh = false,
                    MaBangDiem = mabangdiem,
                    MaCauHoi = x.MaCauHoi.Id,
                    MaKyKT = makykt,
                    QuizType = (QuizType)x.quizType,
                }).ToList();
            return rs;

        }

        /// <summary>
        /// Lưu câu hỏi vào chi tiết bảng điểm
        /// Khởi tạo nội dung chi tiết bảng điểm
        /// </summary>
        /// <param name="cauHois"></param>
        /// <param name="bangDiem"></param>
        private void SaveCauHoiToChiTietBangDiem(List<CauHoiViewModel> cauHois, tblBangDiem bangDiem)
        {
            if (cauHois != null)
            {
                List<tblCauHoi> lst_cauHoi = new List<tblCauHoi>();
                List<int> idCauHois = cauHois.Select(x => x.Id).ToList();
                lst_cauHoi = _uow.Query<tblCauHoi>().Where(x => idCauHois.Contains(x.Id)).ToList();

                foreach (CauHoiViewModel row in cauHois)
                {//Chạy theo từng dòng dữ liệu
                    //tblCauHoi cauHoi = _uow.GetObjectByKey<tblCauHoi>(row.Id);
                    tblCauHoi cauHoi = lst_cauHoi.Where(x => x.Id == row.Id).FirstOrDefault();
                    tblChiTietBangDiem ct = new tblChiTietBangDiem(_uow)
                    {
                        MaBangDiem = bangDiem,
                        MaCauHoi = cauHoi,
                        quizType = cauHoi.quizType,
                        DapAnTrongCauHoi_bak = cauHoi.DapAn,
                        DapAnHocSinhChon = "@@Chưa trả lời",
                        HoanThanh = false,
                        MaKyKT = bangDiem.MaKyKT.MaKyKT,
                    };
                    ct.Save();
                }
                _uow.CommitChanges();
            }
        }
        /// <summary> Version 2:
        /// Lưu câu hỏi vào chi tiết bảng điểm
        /// Khởi tạo nội dung chi tiết bảng điểm
        /// </summary>
        /// <param name="cauHois"></param>
        /// <param name="bangDiem"></param>
        private void SaveCauHoiToChiTietBangDiemV2(List<CauHoiViewModel> cauHois, tblBangDiem bangDiem)
        {
            if (cauHois != null)
            {
                string strSQL = "INSERT INTO tblChiTietBangDiem(MaBangDiem, MaCauHoi, quizType, DapAnTrongCauHoi_bak, DapAnHocSinhChon, HoanThanh, MaKyKT) ";
                strSQL += "VALUES ";

                foreach (CauHoiViewModel row in cauHois)
                {
                    //Chạy theo từng dòng dữ liệu
                    //tblCauHoi cauHoi = _uow.GetObjectByKey<tblCauHoi>(row.Id);
                    strSQL += $"({bangDiem.MaBangDiem}, {row.Id}, {row.quizType}, N'{row.DapAn}', N'@@Chưa trả lời', 0, {bangDiem.MaKyKT.MaKyKT}), ";
                }
                strSQL = strSQL.Left(strSQL.Length - 2);
                _uow.ExecuteNonQuery(strSQL);
            }
        }

        /// <summary>
        /// Tạo danh sách câu hỏi từ thông tin bảng điểm đã có. Lấy danh sách câu hỏi theo thứ tự trong bảng chi tiết bảng điểm
        /// </summary>
        /// <param name="bangDiem"></param>
        /// <returns></returns>
        private List<CauHoiViewModel> TaoDSCauHoi(tblBangDiem bangDiem)
        {
            int stt = 1;
            string proName = "";
            List<tblCauHoi> danhsachCauHoi = _uow.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem == bangDiem).Select(x => x.MaCauHoi).ToList();

            List<CauHoiViewModel> dsCauHoi = new List<CauHoiViewModel>();

            foreach (var s in danhsachCauHoi)
            {
                CauHoiViewModel c = new CauHoiViewModel();
                foreach (var f in c.GetType().GetProperties())
                {
                    proName = f.Name;
                    if (s.GetType().GetProperties().Where(x => x.Name == proName).Count() > 0)
                    {
                        string v;
                        if (s.GetMemberValue(proName) == null) v = null;
                        else
                        {
                            if (proName.EndsWith("Pic"))
                            {
                                v = string.Concat("data:image/png;base64,", Newtonsoft.Json.JsonConvert.SerializeObject(s.GetMemberValue(proName))
                                                .Remove(0, 1).Remove(Newtonsoft.Json.JsonConvert.SerializeObject(s.GetMemberValue(proName)).Length - 2, 1));
                            }
                            else if (proName.Contains("PicPath"))
                            {
                                v = Setting.GetImagePath + s.GetMemberValue(proName);
                            }
                            else if (proName.ToLower() == "noidung")
                            {
                                v = s.GetMemberValue(proName).ToString().Replace("<span class=\"dx-variable\" data-var-start-esc-char=\"\" data-var-end-esc-char=\"\" data-var-value=\"{blank}\">﻿<span contenteditable=\"false\">{blank}</span>﻿</span>", "{blank}");
                            }
                            else
                            {
                                v = s.GetMemberValue(proName).ToString();
                            }
                        }
                        if (f.PropertyType == typeof(Int32))
                        {
                            c.GetType().GetProperty(proName).SetValue(c, v.ToInt32());
                            continue;
                        }
                        c.GetType().GetProperty(proName).SetValue(c, v);
                    }
                }
                c.STT = stt++;
                dsCauHoi.Add(c);
            }
            return dsCauHoi;
        }
        static Dictionary<string, string> ketqua;
        private void SetLockLamBai(bool lck)
        {
            HttpContext.Session["lockbailam"] = lck;
        }

        /// <summary>
        /// Dùng để khóa bài làm của học sinh sau khi nộp
        /// GetLock = true là nộp bài rồi
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [AllowAnonymous]
        public bool GetLockLamBai()
        {
            bool? rs = HttpContext.Session["lockbailam"] as bool?;
            return (rs.HasValue ? rs.Value : false);
        }
        [HttpPost]
        [ValidateInput(false)]
        [AllowAnonymous]
        public async Task<bool> CapNhatThoiGianLamBai(int tgconlai, int mabangdiem)
        {
            //Học sinh đã nộp bài làm nên không cần chạy cập nhật thời gian nữa
            if (GetLockLamBai()) return false;
            //Khi học sinh chưa nộp bài thì chạy lệnh này để xử lý thay đổi thời gian làm bài còn lại
            //phục vụ cho việc khởi tạo lại bài làm của học sinh
            tblBangDiem bangDiem = _uow.GetObjectByKey<tblBangDiem>(mabangdiem);
            if (bangDiem == null) return false;
            bangDiem.ThoiGianConLai = tgconlai;
            bangDiem.Save();
            await _uow.CommitChangesAsync().ConfigureAwait(true);
            return true;
        }
        /// <summary>
        /// Lưu nội dung trả lời của học sinh vào bảng chi tiết câu hỏi
        /// phục vụ cho việc chấm điểm, phục hồi bài làm
        /// </summary>
        /// <param name="model">Chi tiết câu hỏi gửi lên từ View. Ở đây chỉ cần gửi lên chiTietBangDiemId, quizType</param>
        /// <param name="dapanhocsinhchon">Đáp án học sinh chọn, gửi lên từ View</param>
        /// <param name="tgconlai">Thời gian còn lại để cập nhật lại thời gian làm bài của học sinh, 
        /// nhầm kiểm soát thời gian còn lại của học sinh</param>
        /// <returns></returns>
        [HttpPost]
        [ActionName("Save1Cau")]
        public async Task<bool> UpdateChiTietBangDiem(CauHoiViewModel model)
        {
            if (GetLockLamBai()) return false;//Nếu GetLockLamBai là true, nghĩa là học sinh đã nộp bài rồi mà dùng cách
            //nào đó mà nó có thể bấm nộp bài 1 lần nữa
            if (model.DapAnHocSinhChon == null) return false;

            string strSQL = $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'{model.DapAnHocSinhChon.Replace("'", "''")}' where id={model.chiTietBangDiemId};";
            await _uow.ExecuteNonQueryAsync(strSQL).ConfigureAwait(true);
            return true;
        }

        /// <summary>
        /// Lưu bài làm dùng khi học sinh click nộp bài, xử lý lưu trữ bài làm của học sinh
        /// </summary>
        /// <param name="dsmacauhoi"></param>
        /// <param name="dsdapanhocsinhchon"></param>
        /// <param name="tgconlai"></param>
        /// <param name="diembailam"></param>
        /// <returns></returns>
        [HttpPost]
        [ValidateInput(false)]
        [ActionName("ChamDiem_bak")]
        public async Task<bool> LuuBaiLam(int[] dsmacauhoi, string[] dsdapanhocsinhchon, int tgconlai, Single diembailam)
        {

            List<tblChiTietBangDiem> chiTietBangDiem = _uow.Query<tblChiTietBangDiem>()
                        .Where(x => x.MaBangDiem.MaBangDiem == AuthHelper.GetLoggedInUserInfo().mabangdiem).ToList();

            if (chiTietBangDiem == null) return false;
            int i = 0;
            chiTietBangDiem.ForEach(x =>
            {
                //x.HoanThanh = true;
                x.DapAnHocSinhChon = dsdapanhocsinhchon[i++];
            }
            );
            tblKyKT KyKT = await _uow.GetObjectByKeyAsync<tblKyKT>(AuthHelper.GetLoggedInUserInfo().makykt).ConfigureAwait(true);
            if (KyKT.HeSo >= 2)
                diembailam = (Single)Decimal.Round((decimal)diembailam, 1, MidpointRounding.AwayFromZero);
            if (KyKT.HeSo == 1)
                diembailam = (Single)Decimal.Round((decimal)diembailam, 0, MidpointRounding.AwayFromZero);
            tblBangDiem bangDiem = await _uow.GetObjectByKeyAsync<tblBangDiem>(AuthHelper.GetLoggedInUserInfo().mabangdiem).ConfigureAwait(true);
            bangDiem.ThoiGianConLai = tgconlai;
            bangDiem.DaHoanThanh = true;
            bangDiem.SoLanLamBai += 1;
            bangDiem.Diem = diembailam;
            try
            {
                await _uow.CommitChangesAsync().ConfigureAwait(true);
                SetLockLamBai(true);
                return true;
            }
            catch
            {
                return false;
            }
        }

        [HttpPost]
        [ValidateInput(false)]
        [ActionName("ChamDiem")]//Đang sử dụng Action này để chấm điểm cho học sinh
        public async Task<JsonResult> ChamDiem(string[] dsdapanhocsinhchon, int[] dsmaChiTietBangDiem, int mabangdiem, int tgconlai)
        {
            double diembailam = 0.0;
            //Cập nhật dữ liệu của bảng chi tiết bằng ExceuteSQL
            System.Text.StringBuilder strSQL = new System.Text.StringBuilder();
            for (int idx = 0; idx < dsdapanhocsinhchon.Count(); idx++)
            {
                if (dsdapanhocsinhchon[idx][0] == '╥') dsdapanhocsinhchon[idx].Remove(0, 1);
                strSQL.Append("Update tblChiTietBangDiem set DapAnHocSinhChon=N'" + dsdapanhocsinhchon[idx].Replace("'", "''") + "' where id=" + dsmaChiTietBangDiem[idx] + "; ");
            }
            await _uow.ExecuteNonQueryAsync(strSQL.ToString()).ConfigureAwait(true);


            List<tblChiTietBangDiem> chiTietBangDiem = _uow.Query<tblChiTietBangDiem>()
                        .Where(x => x.MaBangDiem.MaBangDiem == mabangdiem).ToList();

            if (chiTietBangDiem == null) return Json(new ChiTietChamDiem());
            ChiTietChamDiem chamDiem = new ChiTietChamDiem();
            double i = 0;
            double diem1Cau = (double)decimal.Round((decimal)10 / chiTietBangDiem.Count(), 2, MidpointRounding.AwayFromZero);
            try
            {
                ///Biến để lưu câu hỏi ấy đúng hay sai! Dùng để gán giá trị vào HoanThanh hoặc DiemChiTiet trong tblChiTietBangDiem
                ///Hoàn thành được xem như đúng hoặc sai
                bool d = false;
                chiTietBangDiem.ForEach(x =>
                { //Loại câu hỏi tự luận chưa tính tự chấm điểm
                    d = false;
                    if (x.quizType == (short)QuizType.MotLuaChon)
                    {
                        if (XuLy.getColumnName(x.MaCauHoi, x.DapAnHocSinhChon) == x.DapAnTrongCauHoi_bak)
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = true,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                            i++;
                            d = true;
                        }
                        else
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = false,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                        }
                    }
                    else if (x.quizType == (short)QuizType.NhieuLuaChon)
                    {
                        string[] hocsinhchon = XuLy.getColumnName(x.MaCauHoi, x.DapAnHocSinhChon).Split('╥');
                        string[] dapAnBAK = x.DapAnTrongCauHoi_bak.Split('╥');
                        if (dapAnBAK.Except(hocsinhchon).Count() == 0 && hocsinhchon.Except(dapAnBAK).Count() == 0)
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = true,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                            i++;
                            d = true;
                        }
                        else
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = false,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                        }
                    }
                    else if (x.quizType == (short)QuizType.GhepNoi)
                    {
                        string[] groups = XuLy.getColumnName(x.MaCauHoi, x.DapAnHocSinhChon).Split('ß');
                        int j = 0;
                        foreach (string group in groups)
                        {
                            if (x.DapAnTrongCauHoi_bak.Split('ß').Contains(group))
                            {
                                chamDiem.noidung.Add(new NoiDungChamDiem
                                {
                                    dapan = XuLy.getTextFromColumnName(x.MaCauHoi, group.Split('╥')[1]),
                                    dung_sai = true,
                                    MaCauHoi = x.MaCauHoi.Id,
                                    QuizType = x.quizType
                                });
                                j++;

                            }
                            else
                            {
                                chamDiem.noidung.Add(new NoiDungChamDiem
                                {
                                    dapan = XuLy.getTextFromColumnName(x.MaCauHoi, group == "@@Chưa trả lời" ? "@@Chưa trả lời" : group.Split('╥')[1]),
                                    dung_sai = false,
                                    MaCauHoi = x.MaCauHoi.Id,
                                    QuizType = x.quizType
                                });
                            }
                        }
                        if (j == x.DapAnTrongCauHoi_bak.Split('ß').Length)
                        {
                            i++;
                            d = true;
                        }
                    }
                    else if (x.quizType == (short)QuizType.SapXep)
                    {
                        if (XuLy.getColumnName(x.MaCauHoi, x.DapAnHocSinhChon) == x.DapAnTrongCauHoi_bak)
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = true,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                            i++;
                            d = true;
                        }
                        else
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = false,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                        }
                    }
                    else if (x.quizType == (short)QuizType.DragWord)
                    {
                        if (XuLy.getColumnName(x.MaCauHoi, x.DapAnHocSinhChon) == x.DapAnTrongCauHoi_bak)
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = true,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                            i++;
                            d = true;
                        }
                        else
                        {
                            chamDiem.noidung.Add(new NoiDungChamDiem
                            {
                                dapan = XuLy.getTextFromColumnName(x.MaCauHoi, x.DapAnTrongCauHoi_bak),
                                dung_sai = false,
                                MaCauHoi = x.MaCauHoi.Id,
                                QuizType = x.quizType
                            });
                        }
                    }
                    x.HoanThanh = d;
                    x.DiemChiTiet = d == true ? diem1Cau : 0;
                });

                diembailam = i / chiTietBangDiem.Count() * 10;
                //tblKyKT KyKT = _uow.GetObjectByKey<tblKyKT>(AuthHelper.GetLoggedInUserInfo().makykt);
                //int heso = _uow.ExecuteScalar($"select Distinct HeSo from tblkykt k where k.MaKyKT = {AuthHelper.GetLoggedInUserInfo().makykt}").ToInt32();
                int heso = _uow.ExecuteScalar($"select Distinct HeSo from tblkykt k, tblBangDiem bd where k.MaKyKT = bd.MaKyKT and bd.MaBangDiem={mabangdiem}").ToInt32();
                diembailam = XuLy.LamTronDiem((decimal)diembailam, heso);
                tblBangDiem bangDiem = _uow.GetObjectByKey<tblBangDiem>(mabangdiem);
                bangDiem.ThoiGianConLai = tgconlai;
                bangDiem.TenMayTinh = TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time")).ToString();
                bangDiem.DaHoanThanh = true;
                bangDiem.SoLanLamBai = bangDiem.MaKyKT.HeSo > 0 ? 1 : bangDiem.SoLanLamBai + 1;
                bangDiem.Diem = diembailam;

                try
                {
                    await _uow.CommitChangesAsync().ConfigureAwait(true);
                    SetLockLamBai(true);
                    chamDiem.diem = diembailam;
                    chamDiem.HienThiDiem = bangDiem.MaKyKT.HienThiDiem;
                    //_uow.Dispose();
                    return Json(chamDiem, JsonRequestBehavior.AllowGet);
                }
                catch
                {
                    return Json(new ChiTietChamDiem());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return Json(new ChiTietChamDiem());
            }
        }
        /// <summary>
        /// Lấy nội dung đúng hoặc sai để tô màu cho những Button
        /// </summary>
        /// <param name="mabangdiem"></param>
        /// <returns></returns>
        [HttpGet]
        [AllowAnonymous]
        public async Task<JsonResult> GetDung_SaiForBTN(int mabangdiem)
        {
            //Hoàn thành ở đây sẽ lưu giá trị đúng hoặc sai của từng câu hỏi
            var data = await _uow.Query<tblChiTietBangDiem>()
                                            .Where(x => x.MaBangDiem.MaBangDiem == mabangdiem)
                                            .Select(x => new
                                            {
                                                Dung_Sai = x.HoanThanh,
                                                QuizType = x.quizType
                                            }).ToListAsync().ConfigureAwait(true);
            return Json(data, JsonRequestBehavior.AllowGet);
        }
        [AllowAnonymous, HttpGet]
        public PartialViewResult PhaoHoa()
        {
            return PartialView();
        }
    }
    public class ThongTinKyKT
    {
        public int TongSoCauHoi { get; set; }
        public int ThoiGianLamBai { get; set; }
        public int MaBangDiem { get; set; }
    }
    public class ChiTietBangDiem
    {
        public int MaCauHoi { get; set; }
        public int MaKyKT { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public bool HoanThanh { get; set; }
        public int MaBangDiem { get; set; }
        public QuizType QuizType { get; set; }
    }
    public class ChiTietChamDiem
    {
        public ChiTietChamDiem(int num)
        {
            noidung = new List<NoiDungChamDiem>(num);
        }
        public ChiTietChamDiem()
        {
            noidung = new List<NoiDungChamDiem>();
        }
        public double diem { get; set; }
        public bool HienThiDiem { get; set; }
        public List<NoiDungChamDiem> noidung { get; set; }
    }
    public class NoiDungChamDiem
    {
        public short QuizType { get; set; }
        public int MaCauHoi { get; set; }
        public bool dung_sai { get; set; }
        public string dapan { get; set; }
    }
    public struct ChamDiem_Err
    {
        public const string KhongTimThayChiTiet = "Không tìm thấy chi tiết bảng điểm";
        public const string LoiKhac = "Xảy ra lỗi khác không chấm được bài";
    }
}
namespace TracNghiemHocSinh
{
    public static class XuLy
    {
        /// <summary>
        /// Lấy tên cột từ câu trả lời của học sinh
        /// </summary>
        /// <param name="traloiHS">Nội dung trả lời của học sinh được lấy từ View</param>
        public static string getColumnName(tblCauHoi cauHoi, string traloiHS)
        {
            string result = "";
            if (cauHoi.quizType == (int)QuizType.GhepNoi || cauHoi.quizType == (short)QuizType.SapXep || cauHoi.quizType == (short)QuizType.DragWord)
            {
                if (traloiHS == "@@Chưa trả lời") return traloiHS;
                string[] groups = traloiHS.Split('ß');
                foreach (string group in groups)
                {
                    string rvGroup = "";
                    if (!string.IsNullOrEmpty(group))
                    {
                        string[] vs = group.Split('╥');
                        foreach (string v in vs)
                        {
                            if (!string.IsNullOrEmpty(v))
                            {
                                foreach (System.Reflection.PropertyInfo pro in cauHoi.GetType().GetProperties()
                                        .Where(x => x.Name.Contains("TraLoi") && x.Name.Contains("Pic") == false))
                                {
                                    if (pro.Name.Contains("Pic")) continue;
                                    if (pro.GetValue(cauHoi) == null) continue;
                                    if (pro.GetValue(cauHoi).ToString() == v)
                                    {
                                        rvGroup += pro.Name + "╥"; break;
                                    }
                                }
                            }
                        }
                        rvGroup = rvGroup.TrimEnd('╥') + "ß";
                    }
                    result += rvGroup;
                }
                return result.TrimEnd('ß');
            }
            else
            {
                string[] vs = traloiHS.Split('╥');
                foreach (string v in vs)
                {
                    if (!string.IsNullOrEmpty(v))
                    {
                        foreach (System.Reflection.PropertyInfo pro in cauHoi.GetType().GetProperties()
                            .Where(x => x.Name.Contains("TraLoi") && !x.Name.Contains("Pic") && !x.Name.EndsWith("Path")))
                        {
                            if (pro.GetValue(cauHoi) == null) continue;
                            if (pro.GetValue(cauHoi).ToString() == v)
                            {
                                result += pro.Name + "╥"; break;
                            }
                        }
                    }
                }
                return result.TrimEnd('╥');
            }

        }
        public static string getTextFromColumnName(tblCauHoi cH, string colName)
        {
            if (colName == "@@Chưa trả lời") return "@@Chưa trả lời";
            if (cH.quizType == (short)QuizType.MotLuaChon)
            {
                return cH.GetMemberValue(colName).ToString();
            }
            else if (cH.quizType == (short)QuizType.NhieuLuaChon)
            {
                string[] s = colName.Split('╥');
                string r = "";
                foreach (string s2 in s)
                {
                    if (s2 == "") continue;
                    r += cH.GetMemberValue(s2).ToString() + "╥";
                }
                r = r.TrimEnd('╥');
                return r;
            }
            else if (cH.quizType == (short)QuizType.GhepNoi || cH.quizType == (short)QuizType.SapXep || cH.quizType == (short)QuizType.DragWord)
            {
                string[] s = colName.Split('ß');
                string r = "";
                foreach (string s2 in s)
                {
                    if (s2 == "") continue;
                    string[] s1 = s2.Split('╥');
                    foreach (string s3 in s1)
                    {
                        r += cH.GetMemberValue(s3).ToString() + '╥';
                    }
                    r = r.TrimEnd('╥');
                    r = r + 'ß';
                }
                r = r.TrimEnd('ß');
                return r;
            }
            else if (cH.quizType == (int)QuizType.TuLuan)
            {
                return "Bài làm tự luận";
            }
            else if (cH.quizType == (int)QuizType.TrueFalse)
            {
                string[] s = colName.Split('╥');
                string r = "";
                r = s[1].Replace("1", "Đúng").Replace("0", "Sai");

                return r;
            }
            return "@@Chưa trả lời";
        }
        public static string ngatDong(tblCauHoi ch, string s)
        {
            s = s.Trim();
            s = s.TrimStart('╥');
            s = s.TrimEnd('╥');
            if (ch.quizType == (short)QuizType.NhieuLuaChon)
            {
                return s.Replace("╥", "<br/>");
            }
            else if (ch.quizType == (short)QuizType.GhepNoi)
            {
                s = s.Replace("╥", "-->");
                return s.Replace("ß", "<br/>");
            }
            else if (ch.quizType == (short)QuizType.DragWord)
            {
                s = "- " + s;
                return s.Replace("ß", "<br/>- ");
            }
            else if (ch.quizType == (short)QuizType.SapXep)
            {
                return s.Replace("ß", "<br/>");
            }
            else if (ch.quizType == (short)QuizType.TrueFalse)
            {
                s = s.Split('╥')[1];
                s = s.Replace("-1", "Chưa trả lời").Replace("1", "Đúng").Replace("0", "Sai").Replace("ß", "<br/>");
                return s;
            }
            else if(ch.quizType ==(short)QuizType.TuLuan)
            {
                try
                {
                    ResultFile result = JsonConvert.DeserializeObject<ResultFile>(s);
                    ResultFile newR = new ResultFile()
                    {
                        fileId = result.fileId,
                        fileName = result.fileName,
                        timeUpload = result.timeUpload
                    };
                    return JsonConvert.SerializeObject(newR);
                }
                catch
                {
                    return s;
                }
            }    
            return s;
        }
        public static double LamTronDiem(string diem, int heso)
        {
            double r = 0;
            string s = diem.Substring(0, diem.Length < 4 ? diem.Length : 4);
            if (heso >= 2)
                r = (double)decimal.Round(decimal.Parse(s), 1);
            if (heso == 1)
                r = (double)decimal.Round(decimal.Parse(s), 0);
            return r;
        }
        public static double LamTronDiem(decimal diem, int heso)
        {
            double r = 0;
            if (heso >= 2)
                r = (double)decimal.Round(diem, 1, MidpointRounding.AwayFromZero);
            else if (heso == 1)
                r = (double)decimal.Round(diem, 0, MidpointRounding.AwayFromZero);
            else r = (double)diem;
            return r;
        }
    }
}