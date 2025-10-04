using DevExpress.Data.Filtering;
using DevExpress.Web.Mvc;
using DevExpress.Web;
using DevExpress.Xpo;
using Hangfire;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Xml;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;
using Microsoft.Graph.Models;
using DevExpress.DataAccess.Wizard.Presenters;
using DevExpress.Web.Internal.XmlProcessor;
using DevExpress.Xpo.DB.Helpers;
using DevExpress.DataAccess.Sql;
using System.Web.Http.Controllers;

namespace TracNghiemHocSinh.Controllers
{
    [CustomAuth("hs")]
    public class LamBaiv2Controller : Controller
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
        #region Xử lý cho view Index
        public ActionResult Index(string makykt, string idhs, string lop)
        {
            if (makykt == null) return RedirectToAction("DsKyThi", "Home");
            int mahocsinh = idhs.Decrypt().ToInt32();
            int _makykt = AuthHelper.GetLoggedInUserInfo().makykt = makykt.Decrypt().ToInt32();
            tblKyKT kt = _uow.GetObjectByKey<tblKyKT>(_makykt);
            tblBangDiem bangdiem = _uow.FindObject<tblBangDiem>(CriteriaOperator.Parse("MaKyKT=? AND HocSinh=?", _makykt, mahocsinh));
            if (bangdiem != null && bangdiem.DaHoanThanh == true && bangdiem.MaKyKT.HeSo != 0) return RedirectToAction("Index", "XemBaiLam", new { makykt = makykt });
            ViewBag.maKyKT = makykt;
            ViewBag.iDHS = idhs;
            ViewBag.lop = lop;
            SetLockLamBai(false);
            AuthHelper.GetLoggedInUserInfo().tenKyKT = kt.TenKyKT;
            ViewBag.maBangDiem = bangdiem == null ? 0 : bangdiem.MaBangDiem;
            return View();
        }
        [HttpGet]
        public async Task<ActionResult> getDataChiTietBangDiem(string makykt, string idhs)
        {
            Setting.setMode = Setting.Mode.Release;

            int soLanLamBai = 0;
            //Có các trường hợp như sau:
            //1: Đây là lần đầu tiên học sinh bấm vào làm bài (nghĩa là chưa có thông tin về bảng điểm)
            //-----giải quyết: tạo bảng điểm cho học sinh và bảng chi tiết bảng điểm
            //-----bộ câu hỏi sẽ được lấy từ API controller
            //2: Học sinh đã vào làm bài tiếp theo vì sự cố
            //-----giải quyết: tiến hành vào lại bài làm
            //-----lấy toàn bộ thông tin bài làm trong bảng chi tiết bảng điểm để hiển thị
            chiTietBangDiems resultData = new chiTietBangDiems();
            int mahocsinh = idhs.Decrypt().ToInt32();
            int _makykt = AuthHelper.GetLoggedInUserInfo().makykt = makykt.Decrypt().ToInt32();
            if (string.IsNullOrEmpty(makykt) || string.IsNullOrEmpty(idhs))
            {
                Response.StatusCode = (int)System.Net.HttpStatusCode.BadRequest;
                return Content("Thông tin liên kết không chính xác!");
            }
            tblBangDiem bangdiem = _uow.FindObject<tblBangDiem>(CriteriaOperator.Parse("MaKyKT=? AND HocSinh=?", _makykt, mahocsinh));
            //Nếu là ôn tập thị hệ số là 0
            if (Setting.getMode == Setting.Mode.Release && bangdiem != null)
            {
                if (bangdiem.MaKyKT.HeSo == 0)//Khi hệ số bằng không thì reset tất cả bảng điểm và chi tiết bài làm
                {
                    //string strSQL = $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'@@Chưa trả lời', HoanThanh='false' WHERE MaBangDiem={bangdiem.MaBangDiem}";
                    string strSQL = $"Delete tblChiTietBangDiem where MaBangDiem={bangdiem.MaBangDiem}; Delete tblBangDiem where MaBangDiem={bangdiem.MaBangDiem}";
                    soLanLamBai = bangdiem.SoLanLamBai;
                    _uow.ExecuteNonQuery(strSQL);
                    bangdiem = null;
                }
            }
            tblKyKT kyKT = await _uow.GetObjectByKeyAsync<tblKyKT>(_makykt).ConfigureAwait(true);

            //Trường hợp 2 học sinh đã có làm bài rồi 
            //tiến hành lấy lại dữ liệu
            //Nếu đã có dữ liệu bảng điểm tiến hành tìm chi tiết bảng điểm và đưa vào LocalStore
            if (bangdiem != null)
            {
                resultData = makeChiTietBangDiem(bangdiem);
            }
            else
            {
                bangdiem = new tblBangDiem(_uow)
                {
                    DaHoanThanh = false,
                    Diem = -1,
                    HocSinh = _uow.GetObjectByKey<tblHocSinh>(mahocsinh),
                    MaKyKT = kyKT,
                    ThoiGianConLai = kyKT.ThoiGianLamBai,
                    TenMayTinh = "TM-Thuận",
                    SoLanLamBai = soLanLamBai
                };
                bangdiem.Save();//Có trường hợp 2 bạn save cùng lúc nội dung câu hỏi được gắp đôi lên trong bảng Chi tiết câu hỏi
                _uow.CommitChanges();
            }

            AuthHelper.GetLoggedInUserInfo().tenKyKT = bangdiem.MaKyKT.TenKyKT;
            if (resultData.cauHois == null || resultData.cauHois.Count == 1 || bangdiem != null)
            {
                //Bắt đầu lấy thông tin của bài làm nới
                resultData.cauHois = new List<CauHoiViewModel>();
                resultData.cauHois = getCauHois(kyKT).data;
                resultData.cauHois.Insert(0, new CauHoiViewModel());
                resultData.chiTiets = makeChiTietBangDiem(bangdiem, resultData.cauHois);
            }
            TempData["tenKyKT"] = bangdiem.MaKyKT.TenKyKT;
            ViewBag.maBangDiem = bangdiem.MaBangDiem;
            //Bắt đầu kiểm tra số lượng từ cấu hình của kỳ kiểm tra so với số lượng từ bộ câu hỏi vừa được lấy
            //Biến lưu trữ số lượng câu hỏi từng loại từ bộ câu hỏi vừa được lấy
            Dictionary<string, int> dic = new Dictionary<string, int>();
            //Phân tách số lượng từng loại câu hỏi từ kỳ kiểm tra
            string[] soLuongCauHoi = kyKT.LuaChonPhanLoaiCauHoi.Split(',');
            string thongbao = "";
            for (int i = 1; i <= soLuongCauHoi.Length; i++)
            {
                dic.Add(i.ToString(), resultData.cauHois.Where(x => x.quizType == i).Count());
            }
            foreach (string s in soLuongCauHoi)
            {
                string qType = s.Split(':')[0];
                short qSoLuong = (short)s.Split(':')[1].ToInt16();
                if (qSoLuong > dic[qType])
                {
                    string _qtype = qType == "1" ? "một lựa chọn" : qType == "2" ? "nhiều lựa chọn" : qType == "3" ? "ghép nối" : qType == "4" ? "sắp xếp" : qType == "5" ?
                        "tự luận" : qType == "6" ? "kéo thả" : qType == "7" ? "đúng sai" : "khác";
                    thongbao += $"Câu hỏi {_qtype} thiếu {qSoLuong - dic[qType]} câu; ";
                }
            }
            if (thongbao != "")
            {
                resultData.cauHois[0].NoiDung = thongbao;
                return Json(resultData, JsonRequestBehavior.AllowGet);
            }
            return Json(resultData, JsonRequestBehavior.AllowGet);
        }
        private DSCauHoi getCauHois(tblKyKT kyKT)
        {
            //string urL = Request.Url.OriginalString;
            //urL = urL.Substring(0, urL.Length - Request.Url.PathAndQuery.Length);
            //urL = urL + "/api/cauhoi/get?makykt="+makykt;

            var cauController = new CauHoiController
            {
                Request = new HttpRequestMessage()
            };
            cauController.Request.Properties[System.Web.Http.Hosting.HttpPropertyKeys.HttpConfigurationKey] = new System.Web.Http.HttpConfiguration();
            var responseMessage = cauController.GetForLamBaiv2(kyKT, new DevExtreme.AspNet.Mvc.DataSourceLoadOptions());
            var cauhoifromResponse = responseMessage.Content.ReadAsStringAsync().Result;
            DSCauHoi cauhois = JsonConvert.DeserializeObject<DSCauHoi>(cauhoifromResponse);
            return cauhois;
        }
        private List<chiTiet> makeChiTietBangDiem(tblBangDiem bangDiem, List<CauHoiViewModel> cauHois)
        {
            List<chiTiet> result = new List<chiTiet>();
            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);
            result.Add(new chiTiet()
            {
                DapAnHocSinhChon = vietnamTime.ToString("yyyy-MM-dd HH:mm:ss"),
                CauHoiId = bangDiem.MaKyKT.TronTL.ToInt16(),
                Id = -1,
                quizType = 1,
            });
            if (bangDiem.tblChiTietBangDiems.Count() <= 1)
            {//make sqlStr
                string strSQL = "INSERT INTO tblChiTietBangDiem(MaBangDiem, MaCauHoi, quizType, DapAnTrongCauHoi_bak, DapAnHocSinhChon, HoanThanh, MaKyKT) ";
                strSQL += "VALUES ";
                foreach (CauHoiViewModel cauHoi in cauHois)
                {//Chạy theo từng dòng dữ liệu
                    if (cauHoi.Id == 0) continue;
                    strSQL += $"({bangDiem.MaBangDiem}, {cauHoi.Id}, {cauHoi.quizType}, N'{cauHoi.DapAn.Decrypt().Split('♀')[0]}', N'@@Chưa trả lời', 0, {bangDiem.MaKyKT.MaKyKT}), ";
                }
                strSQL = strSQL.Left(strSQL.Length - 2);
                _uow.ExecuteNonQuery(strSQL);
            }
            foreach (CauHoiViewModel cauHoi in cauHois)
            {//Chạy theo từng dòng dữ liệu
                if (cauHoi.Id == 0) continue;
                result.Add(new chiTiet { CauHoiId = cauHoi.Id, DapAnHocSinhChon = "@@Chưa trả lời", quizType = cauHoi.quizType });
            }

            List<tblChiTietBangDiem> listChiTiet = _uow.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem == bangDiem).ToList();
            int i = 1;
            listChiTiet.ForEach((x) =>
            {
                result[i].Id = x.Id;
                cauHois[i++].chiTietBangDiemId = x.Id;
            });
            return result;
        }
        public JsonResult writeTenKyKT()
        {
            if (!string.IsNullOrEmpty(TempData["tenKyKT"] as string))
                return Json(TempData["tenKyKT"] as string, JsonRequestBehavior.AllowGet);
            return Json("", JsonRequestBehavior.AllowGet);
        }
        private void add_DefaultChiTietBangDiem(ref List<chiTietBangDiem> chiTietBangDiems)
        {
            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);
            chiTietBangDiem chiTietBangDiem = new chiTietBangDiem()
            {
                chiTiet = new chiTiet()
                {
                    DapAnHocSinhChon = vietnamTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    CauHoiId = -1,
                    Id = -1,
                    quizType = 1,
                },
                cauHoi = new CauHoiViewModel(),
            };
            chiTietBangDiems.Add(chiTietBangDiem);
        }
        /// <summary>
        /// Tạo viewbag chiTietBangDiem
        /// </summary>
        /// <param name="bangDiem"></param>
        private chiTietBangDiems makeChiTietBangDiem(tblBangDiem bangDiem)
        {
            List<chiTietBangDiem> chiTietBangDiems = new List<chiTietBangDiem>();
            add_DefaultChiTietBangDiem(ref chiTietBangDiems);
            chiTietBangDiems[0].chiTiet.CauHoiId = bangDiem.MaKyKT.TronTL.ToInt16();
            HttpCookie cookie = new HttpCookie("trontraloi");
            cookie.Value = bangDiem.MaKyKT.TronTL.ToString();

            chiTietBangDiems.AddRange(bangDiem.tblChiTietBangDiems.Select((x, index) => new chiTietBangDiem()
            {
                chiTiet = new chiTiet()
                {
                    DapAnHocSinhChon = "@@Chưa trả lời",
                    CauHoiId = x.MaCauHoi.Id,
                    Id = x.Id,
                    quizType = x.quizType,
                },
                cauHoi = new CauHoiViewModel()
                {
                    STT = index + 1,
                    Id = x.MaCauHoi.Id,
                    chiTietBangDiemId = x.Id,
                    NoiDung = x.MaCauHoi.NoiDung,
                    NoiDungPicPath = x.MaCauHoi.NoiDungPicPath,
                    quizType = x.MaCauHoi.quizType,
                    TraLoi1 = x.MaCauHoi.TraLoi1,
                    TraLoi2 = x.MaCauHoi.TraLoi2,
                    TraLoi3 = x.MaCauHoi.TraLoi3,
                    TraLoi4 = x.MaCauHoi.TraLoi4,
                    TraLoi5 = x.MaCauHoi.TraLoi5,
                    TraLoi6 = x.MaCauHoi.TraLoi6,
                    TraLoi7 = x.MaCauHoi.TraLoi7,
                    TraLoi8 = x.MaCauHoi.TraLoi8,
                },
            }).ToList());

            return new chiTietBangDiems { chiTiets = chiTietBangDiems.Select(x => x.chiTiet).ToList(), cauHois = chiTietBangDiems.Select(x => x.cauHoi).ToList() };
        }
        #endregion
        //================================================================================================================================================================================
        #region Xử lý cập nhật nội dung câu trả lời của học sinh
        /// <summary>
        /// Xử lý cập nhật dữ liệu toàn bộ bài làm của học sinh
        /// </summary>
        /// <param name="maBangDiem"></param>
        /// <param name="thoiGianConLai"></param>
        /// <param name="chiTietBangDiems"></param>
        /// <returns></returns>
        [HttpPost]
        [AllowAnonymous]
        private async Task<bool> capNhatDuLieuBaiLam(int maBangDiem, int thoiGianConLai, List<chiTiet> chiTietBangDiems)
        {
            //VÌ một lí do nào đó mà có thể chạy cập nhật 1 lần nữa nhưng bài đã lock thì không thực hiện chạy nữa
            if (GetLockLamBai()) return false;

            string strSQL = "";
            foreach (chiTiet chiTiet in chiTietBangDiems)
            {
                if (chiTiet.CauHoiId > 0)
                {
                    if (chiTiet.quizType == (short)QuizType.DragWord) //trường hợp này sẽ sai khi trong đáp án có số 0
                    {
                        chiTiet.DapAnHocSinhChon = chiTiet.DapAnHocSinhChon.Replace("0ß", "@@Không lựa chọnß");
                        chiTiet.DapAnHocSinhChon = chiTiet.DapAnHocSinhChon.Replace("ß0", "ß@@Không lựa chọn");
                    }
                    else if (chiTiet.quizType == (short)QuizType.TuLuan && chiTiet.DapAnHocSinhChon!="@@Chưa trả lời")
                    {
                        ResultFile resultFile = JsonConvert.DeserializeObject<ResultFile>(chiTiet.DapAnHocSinhChon);

                        if(resultFile.previewLink.StartsWith("http"))
                        {
                            var uri = new Uri(resultFile.previewLink);
                            var querystring = HttpUtility.ParseQueryString(uri.Query);
                            querystring.Remove("access_token");
                            // Xử lý lại phần base URL
                            string baseUrl = uri.GetLeftPart(UriPartial.Path);

                            // Gắn lại query string (nếu còn)
                            string newQuery = querystring.ToString();
                            resultFile.previewLink=string.IsNullOrEmpty(newQuery) ? baseUrl : $"{baseUrl}?{newQuery}";
                            chiTiet.DapAnHocSinhChon = JsonConvert.SerializeObject(resultFile);
                        }    
                    }
                    strSQL += $"UPDATE tblChiTietBangDiem SET DapAnHocSinhChon=N'{chiTiet.DapAnHocSinhChon}' , MaCauHoi={chiTiet.CauHoiId} , quizType={chiTiet.quizType} , DapAnTrongCauHoi_bak= (select dapan from tblcauhoi where id={chiTiet.CauHoiId}) WHERE Id = ${chiTiet.Id}; ";
                }
            }
            strSQL += $"UPDATE tblBangDiem SET ThoiGianConLai={thoiGianConLai} WHERE MaBangDiem={maBangDiem}; ";
            try
            {
                await _uow.ExecuteNonQueryAsync(strSQL).ConfigureAwait(false);

                return true;
            }
            catch
            {
                return false;
            }

        }
        #region Lưu dữ liệu từng câu hỏi - áp dụng Queue
        [AllowAnonymous]
        [HttpPost]
        [ActionName("Save1Cau")]
        public bool LiveSave(string chiTietBangDiemId, string noiDungTraLoi)
        {
            if (GetLockLamBai()) return false;//Nếu GetLockLamBai là true, nghĩa là học sinh đã nộp bài rồi mà dùng cách
            //nào đó mà nó có thể bấm nộp bài 1 lần nữa
            if (noiDungTraLoi == null || noiDungTraLoi == "@@Chưa trả lời") return false;
            BackgroundJob.Enqueue(() =>
                  doLiveSave(chiTietBangDiemId, noiDungTraLoi)
            );
            return true;
        }
        [AllowAnonymous]
        public async Task doLiveSave(string chiTietBangDiemId, string noiDungTraLoi)
        {
            string strSQL = $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'{noiDungTraLoi.Replace("'", "''")}' where id={chiTietBangDiemId};";
            await _uow.ExecuteNonQueryAsync(strSQL).ConfigureAwait(false);
        }
        [AllowAnonymous]
        private void SetLockLamBai(bool lck)
        {
            HttpContext.Session["lockbailam"] = lck;
        }
        [AllowAnonymous]
        private bool GetLockLamBai()
        {
            bool? rs = HttpContext.Session["lockbailam"] as bool?;
            return (rs.HasValue ? rs.Value : false);
        }
        #endregion
        [AllowAnonymous]
        [HttpPost]
        [ValidateInput(false)]
        [ActionName("ChamDiem")]
        public async Task<JsonResult> chamDiem(int maBangDiem, int thoiGianConLai, List<chiTiet> chiTietBangDiems)
        {
            double diembailam = 0.0;
            //Xử lý cập nhật dữ liệu lần cuối cùng để chuẩn bị cho việc tính điểm
            await capNhatDuLieuBaiLam(maBangDiem, thoiGianConLai, chiTietBangDiems);
            //if (resultUpdate == false)
            //    return Json(new { success = false, message = "The assignment has been graded." });

            //Cho phép xử lý trước sau đó khóa bài làm
            SetLockLamBai(true);

            //Lấy chi tiết bảng điểm đang được lưu trên hệ thống
            List<tblChiTietBangDiem> chiTietBangDiem = _uow.Query<tblChiTietBangDiem>().Where(x => x.MaBangDiem.MaBangDiem == maBangDiem).ToList();

            if (chiTietBangDiem == null || chiTietBangDiem.Count == 0)
            {
                return Json(new Exception($"Không tìm thấy chi tiết bảng điểm \"{maBangDiem}\""));
            }

            //double diem1Cau = (double)decimal.Round((decimal)10 / chiTietBangDiem.Count(), 2, MidpointRounding.AwayFromZero);

            double diem1Cau_TracNghiem = 0, diem1Cau_DragDrop = 0;

            int tongSoCau_TracNghiem = chiTietBangDiem.Where(x => x.MaCauHoi.quizType != (short)QuizType.DragWord && x.MaCauHoi.quizType != (short)QuizType.TuLuan).Count();
            if (tongSoCau_TracNghiem > 0)
            {
                diem1Cau_TracNghiem = (double)decimal.Round((decimal)7 / tongSoCau_TracNghiem, 5, MidpointRounding.AwayFromZero);
            }

            int tongSoCau_DragDrop = chiTietBangDiem.Where(x => x.MaCauHoi.quizType == (short)QuizType.DragWord || x.MaCauHoi.quizType == (short)QuizType.TuLuan).Count();
            if (tongSoCau_DragDrop > 0)
            {
                diem1Cau_DragDrop = (double)decimal.Round((decimal)3 / tongSoCau_DragDrop, 5, MidpointRounding.AwayFromZero);
            }

            if (tongSoCau_DragDrop == 0)
            {
                diem1Cau_TracNghiem = diem1Cau_TracNghiem + ((double) 3 / tongSoCau_TracNghiem);
            }

            List<noiDungDaChamDiem> noiDungDaChamDiems = new List<noiDungDaChamDiem>();

            foreach (tblChiTietBangDiem chiTiet in chiTietBangDiem)
            {//tiến hành kiểm tra đáp án của tất cả các câu hỏi được trả lời
                noiDungDaChamDiem noiDungChamDiem = chiTiet.KiemTraDapAn(chiTiet.quizType == (short)QuizType.DragWord ? diem1Cau_DragDrop : diem1Cau_TracNghiem);
                chiTiet.HoanThanh = noiDungChamDiem.dung_sai;
                chiTiet.DiemChiTiet = noiDungChamDiem.diem;
                noiDungDaChamDiems.Add(noiDungChamDiem);
            }
            //double soLuongCauDung = noiDungDaChamDiems.Where(x=>x.dung_sai==true).Count();
            //diembailam = soLuongCauDung * diem1Cau;

            //Tính điểm bài làm
            diembailam = noiDungDaChamDiems.Sum(x => x.diem);
            diembailam = (Single)Decimal.Round((decimal)diembailam, 1, MidpointRounding.AwayFromZero);
            //Lấy thông tin của bảng điểm để tiến hành cập nhật thông tin bảng điểm
            tblBangDiem bangDiem = await _uow.GetObjectByKeyAsync<tblBangDiem>(maBangDiem).ConfigureAwait(true);
            bangDiem.DaHoanThanh = true;
            if (bangDiem.MaKyKT.HeSo >= 2)
                diembailam = (Single)Decimal.Round((decimal)diembailam, 1, MidpointRounding.AwayFromZero);
            if (bangDiem.MaKyKT.HeSo == 1)
                diembailam = (Single)Decimal.Round((decimal)diembailam, 0, MidpointRounding.AwayFromZero);
            diembailam = double.Parse(diembailam.ToString("F1"));
            bangDiem.Diem = diembailam;
            bangDiem.TenMayTinh = DateTime.Now.ToString();
            if (bangDiem.MaKyKT.HeSo == 0) bangDiem.SoLanLamBai += 1; else bangDiem.SoLanLamBai = 1;
            bangDiem.Save();
            await _uow.CommitChangesAsync().ConfigureAwait(false);
            //Chi tiết nội dung đã được chấm điểm
            //Object được tạo ra để mang thông tin ra View

            chiTietDaChamDiem chiTietDaChamDiem = new chiTietDaChamDiem(diembailam, noiDungDaChamDiems, bangDiem.MaKyKT.HienThiDiem);

            return Json(chiTietDaChamDiem, JsonRequestBehavior.AllowGet);
        }
        #endregion
        //================================================================================================================================================================================
        #region Xử lý cho partialView SttCauHoi
        [HttpPost]
        public PartialViewResult partSttCauHoi(string makykt, string idhs)
        {
            //Cần tổng số câu hỏi cần tạo button
            int _makykt = -1;
            int mahocsinh = -1;
            try
            {
                _makykt = int.Parse(makykt.Decrypt());
                mahocsinh = idhs.Decrypt().ToInt16();
            }
            catch
            {
                return PartialView("Không tìm thấy kỳ kiểm tra trên");
            }

            var kykt = _uow.Query<tblKyKT>().Where(x => x.MaKyKT == _makykt).LastOrDefault();
            if (kykt == null) return PartialView("Không tìm thấy kỳ kiểm tra trên");
            int tongSoCauHoiCanLay = kykt.TongSoCauHoi;

            var y = _uow.Query<tblBangDiem>().Where(x => x.MaKyKT.MaKyKT == _makykt && x.HocSinh.Id == mahocsinh);
            if (y.Count() == 0)
            {
                tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(_makykt);
                tblBangDiem bangDiem = new tblBangDiem(_uow)
                {
                    DaHoanThanh = false,
                    Diem = -1,
                    HocSinh = _uow.GetObjectByKey<tblHocSinh>(mahocsinh),
                    MaKyKT = kyKT,
                    ThoiGianConLai = kyKT.ThoiGianLamBai,
                    TenMayTinh = "TM-Thuận",
                    SoLanLamBai = 0
                };
                bangDiem.Save();
                _uow.CommitChanges();
            }
            BangDiemInfo bangdiemInfo = _uow.Query<tblBangDiem>().Where(x => x.MaKyKT.MaKyKT == _makykt && x.HocSinh.Id == mahocsinh).Take(1)
                .Select(x => new BangDiemInfo
                {
                    ThoiGianConLai = x.ThoiGianConLai,
                    MaBangDiem = x.MaBangDiem,
                }).Single();

            int thoigian = Math.Min(kykt.ThoiGianLamBai, bangdiemInfo.ThoiGianConLai);
            ThongTinKyKTv2 thongTin = new ThongTinKyKTv2()
            {
                ThoiGianLamBai = thoigian,
                TongSoCauHoi = tongSoCauHoiCanLay,
                MaBangDiem = bangdiemInfo.MaBangDiem
            };
            return PartialView(thongTin);
        }
        #endregion
        #region Xử lý cho partialView NoiDungCauHoi
        [ValidateInput(false)]
        [HttpPost]
        public PartialViewResult partNoiDungCauHoi(List<CauHoiViewModel> model, string makykt)
        {
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(makykt.Decrypt().ToInt16());
            ViewBag.TronTraLoi = kyKT.TronTL;
            List<CauHoiViewModel> result = new List<CauHoiViewModel>();
            result.AddRange(model.Skip(1).Take(model.Count - 1));
            return PartialView(result);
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
        }
        #endregion
        [HttpGet]
        public JsonResult getTronTraLoi(string makykt)
        {
            tblKyKT kyKT = _uow.GetObjectByKey<tblKyKT>(makykt.Decrypt().ToInt16());
            return Json(kyKT.TronTL, JsonRequestBehavior.AllowGet);
        }
        public PartialViewResult partDragWord(int idCauHoi, int chiTietBangDiemId)
        {
            tblCauHoi tblcauHoi = _uow.Query<tblCauHoi>().Where(x => x.Id == idCauHoi).FirstOrDefault();
            CauHoiViewModel cauHoi = tblcauHoi.CastTo<CauHoiViewModel>();
            cauHoi.chiTietBangDiemId = chiTietBangDiemId;
            return PartialView(cauHoi);
        }
        public PartialViewResult partGhepNoi(int idCauHoi, int chiTietBangDiemId)
        {
            tblCauHoi tblcauHoi = _uow.Query<tblCauHoi>().Where(x => x.Id == idCauHoi).FirstOrDefault();
            CauHoiViewModel cauHoi = tblcauHoi.CastTo<CauHoiViewModel>();
            cauHoi.chiTietBangDiemId = chiTietBangDiemId;
            return PartialView(cauHoi);
        }
        public PartialViewResult partTuLuan(int idCauHoi, int chiTietBangDiemId)
        {
            tblCauHoi tblcauHoi = _uow.Query<tblCauHoi>().Where(x => x.Id == idCauHoi).FirstOrDefault();
            CauHoiViewModel cauHoi = tblcauHoi.CastTo<CauHoiViewModel>();
            cauHoi.chiTietBangDiemId = chiTietBangDiemId;
            return PartialView(cauHoi);
        }
        public ActionResult SpreadsheetComponentPartial()
        {
            return PartialView("SpreadsheetComponentPartial");
        }
        #region Xử lý file upload lên sharepoint
        [AllowAnonymous]
        [HttpPost]
        public ActionResult UploadFileSharePoint(int chiTietBangDiemId,string originFileName)
        {
            try
            {
                UploadControlExtension.GetUploadedFiles("uploadControl" + chiTietBangDiemId,
                    new UploadControlValidationSettings(),
                    (s, e) => fileUploadCompleteHandler(s, e, originFileName));

                return null; // Cần return null vì quá trình upload là callback
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Upload error: " + ex.Message);
                if (ex.InnerException != null)
                    System.Diagnostics.Debug.WriteLine("Inner exception: " + ex.InnerException.Message);

                return JavaScript("alert('Đã xảy ra lỗi: " + ex.Message.Replace("'", "\\'") + "');");
            }
        }
        [AllowAnonymous]
        private void fileUploadCompleteHandler(object sender, FileUploadCompleteEventArgs e,string originFileName)
        {
            try
            {
                TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                DateTime vietnamTime = TimeZoneInfo.ConvertTime(DateTime.Parse(DateTime.Now.ToString()), vietnamTimeZone);

                ApplicationUser user = getInfoUser();
                // Xác nhận file đã được upload thành công
                if (e.UploadedFile != null)
                {
                    string folderUpload =GetNamHoc() +"\\" + user.MaTruong + "\\" + user.tenKyKT + "\\" + user.Lop;

                    string fileName = e.UploadedFile.FileName;
                   
                    e.ErrorText = "";

                    ResultFile rf = makeInfo(folderUpload, fileName, e.UploadedFile.ContentLength.ToString(), vietnamTime.ToString(), originFileName, "fileEmbedLink");
                    string strResult = JsonConvert.SerializeObject(rf);
                    // Trả về dữ liệu cho client
                    e.CallbackData = Newtonsoft.Json.JsonConvert.SerializeObject(new
                    {
                        success = true,
                        message = "Upload thành công!",
                        fileId=strResult
                    });
                    e.IsValid = true;
                }
                else
                {
                    e.IsValid = false;
                    e.ErrorText = "Không tìm thấy file được upload";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Upload complete handler error: " + ex.Message);
                e.IsValid = false;
                e.ErrorText = "Lỗi: " + ex.Message;
            }
        }
        [AllowAnonymous]
        private ApplicationUser getInfoUser()
        {
            //Lấy thông tin từ requestPath
            Uri uri = new Uri(HttpContext.Request.UrlReferrer.ToString());
            var query = HttpUtility.ParseQueryString(uri.Query);
            string makykt = query.Get("makykt").Decrypt();
            string mahocsinh = query.Get("idhs").Decrypt();
            tblKyKT obKyKT = _uow.Query<tblKyKT>().Single(x => x.MaKyKT.ToString() == makykt);

            ApplicationUser user = new ApplicationUser()
            {
                tenKyKT = obKyKT.TenKyKT,
                MaTruong = obKyKT.MaTruong.MaTruong,
                Lop = obKyKT.tblBangDiems.Single(x => x.HocSinh.Id.ToString() == mahocsinh).HocSinh.Lop
            };
            return user;
        }
        [AllowAnonymous]
        public async Task<string> GetResultFileAsync(string resultStr)
        {
            SharePointHelper sharePointHelper = new SharePointHelper();
            ResultFile fileInfo = JsonConvert.DeserializeObject<ResultFile>(resultStr);

            string fileId = await sharePointHelper.GetFileId(fileInfo.fileId + "\\" + fileInfo.fileName);
            string fileEmbedLink = await sharePointHelper.GetEmbedLink(fileId);

            fileInfo.fileId = fileId;
            fileInfo.previewLink = fileEmbedLink;

            return JsonConvert.SerializeObject(fileInfo);
        }
        [AllowAnonymous]
        [HttpPost]
        [Route("bai-lam/checkfilexists")]
        public async Task<JsonResult> CheckFileExists(string fileName,bool delete=true)
        {
            try
            {
                ApplicationUser user = getInfoUser();
                string folderUpload = GetNamHoc() + "\\" + user.MaTruong + "\\" + user.tenKyKT + "\\" + user.Lop;

                SharePointHelper sharePointHelper = new SharePointHelper();
                string fileIdResult  =await sharePointHelper.GetFileId(folderUpload + "\\" + fileName);
                if (fileIdResult == null)
                {
                    return Json(new { success = false, message = "Tệp không tồn tại trên hệ thống! Bạn có thể tải lên tệp mới!" });
                }
                else
                {
                    if (delete)
                    {
                        try{
                            await sharePointHelper.DeleteFile(fileIdResult);
                            return Json(new { success = true, message = "Đã sẵn sàn để tải lên tệp mới!" });
                        }
                        catch (Exception ex)
                        {
                            return Json(new { success = false, message = "Lỗi xóa tệp: " + ex.Message });
                        }
                    }
                    else
                    {
                        return Json(new { success = true, message = "Tệp tồn tại nhưng chưa được xóa!" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi không lấy được thông tin fileId: " + ex.Message });
            }
        }
        public PartialViewResult gridViewFiles(string data)
        {
            if(string.IsNullOrEmpty(data))
            {
                return PartialView(new ResultFile());
            }
            ResultFile resultFile = JsonConvert.DeserializeObject<ResultFile>(data);
            return PartialView(resultFile);
        }
        #endregion

        #region code cũ
        //[HttpPost]
        //[Route("bai-lam/uploadfile")]
        //public async Task<ActionResult> UploadFile(HttpPostedFileBase file, string chiTietBangDiemId)
        //{
        //    try
        //    {
        //        //bool test = true;
        //        ApplicationUser user = AuthHelper.GetLoggedInUserInfo();
        //        string _fileName = $"{user.STTTrongLop}.{user.HoTen}-{chiTietBangDiemId}";
        //        string _path = GetNamHoc() + $"/{user.MaTruong}/{user.tenKyKT}" + $"/{user.Lop}";
        //        if (user.tenKyKT == null)
        //        {
        //            return Json(new { success = false, message = "Không tìm thấy kỳ kiểm tra. Cần refresh lại trang web hoặc vào lại bài làm" });
        //        }
        //        string contentType = file.ContentType;
        //        if (file != null && file.ContentLength > 0)
        //        {
        //            string connectionId = HttpContext.Request.Headers["Connection-ID"];
        //            //Kiểm tra và xử lý những file bị dư thừa
        //            SharePointHelper sharePointHelper = new SharePointHelper();
        //            //Upload file lên SharePoint
        //            using (Stream fstream = file.InputStream)
        //            {
        //                //byte[] content = new byte[fstream.Length];
        //                //content = fstream.ToByteArray();
        //                var fileInfo = await sharePointHelper.UploadFile(_path, _fileName, fstream, contentType, connectionId).ConfigureAwait(false);
        //                ResultFile rf = makeInfo(fileInfo, file.FileName);
        //                string strResult = JsonConvert.SerializeObject(rf);

        //                return Json(new { success = true, message = "Upload thành công.", fileId = $"{strResult}" });
        //            }

        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "Vui lòng chọn tệp." });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "Lỗi: " + ex.Message });
        //    }

        //}
        //if (file != null && file.ContentLength > 0)
        //{
        //    try
        //    {
        //        string filePath = Path.Combine(Server.MapPath("~/App_Data/"), Path.GetFileName(file.FileName)); // Lưu tạm file vào server để upload.
        //        file.SaveAs(filePath);

        //        string uploadResponse = await OneDriveHelper.UploadFileToOneDrive(filePath, GetNamHoc(), $"{user.MaTruong}/{user.tenKyKT}",
        //            $"{user.Lop}", $"{user.STTTrongLop}.{user.HoTen}-{chiTietBangDiemId}").ConfigureAwait(true); //Upload lên drive

        //        System.IO.File.Delete(filePath); //Xóa file tạm.

        //        if (uploadResponse == null || uploadResponse == "Không tìm thấy siteId")
        //        {
        //            return Json(new { success = false, message = "Upload thất bại." });
        //        }
        //        dynamic uploadResult = JsonConvert.DeserializeObject(uploadResponse);

        //        if (uploadResult != null)
        //        {
        //            string fileId = uploadResult.id;
        //            string fileName = uploadResult.name;
        //            string fileSize = uploadResult.size;

        //            string timeUpload = uploadResult.createdDateTime;
        //            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        //            DateTime vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.Parse(timeUpload), vietnamTimeZone);
        //            timeUpload = vietnamTime.ToString();

        //            string originalFileName = file.FileName;
        //            ResultFile resultFile = new ResultFile(fileId, fileName, fileSize, timeUpload, file.FileName);
        //            string strResult = JsonConvert.SerializeObject(resultFile);
        //            return Json(new { success = true, message = "Upload thành công.", fileId = $"{strResult}" });
        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "Upload thất bại." });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "Lỗi: " + ex.Message });
        //    }
        //}
        //else
        //{
        //    return Json(new { success = false, message = "Vui lòng chọn tệp." });
        //}
        #endregion
        [AllowAnonymous]
        private ResultFile makeInfo(Microsoft.Graph.Models.DriveItem driveItem, string originFileName)
        {
            string fileId = driveItem.Id;
            string fileName = driveItem.Name;
            string fileSize = driveItem.Size.ToString();
            string timeUpload = driveItem.CreatedDateTime.Value.DateTime.ToString();
            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.Parse(timeUpload), vietnamTimeZone);
            timeUpload = vietnamTime.ToString();
            ResultFile resultFile = new ResultFile(fileId, fileName, fileSize, timeUpload, originFileName,"");
            return resultFile;
        }
        [AllowAnonymous]
        private ResultFile makeInfo(string fileId, string fileName, string fileSize, string timeUpload, string originFileName, string previewLink)
        {
            return new ResultFile(fileId, fileName, fileSize, timeUpload, originFileName, previewLink);
        }
        [AllowAnonymous]
        public string GetNamHoc()
        {
            string filePath = Server.MapPath("~/Config/config.xml");

            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(filePath);
            XmlNode namHocNode = xmlDoc.SelectSingleNode("//namhoc");
            if (namHocNode != null)
            {
                return namHocNode.InnerText;
            }
            else
            {
                return null;
            }
        }
    }
}