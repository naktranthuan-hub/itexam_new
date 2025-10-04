using DevExpress.Xpo;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;

namespace TracNghiemHocSinh.Controllers
{
    [Route("api/WebAPI/{action}", Name = "WebAPI")]
    public class WebAPIController : ApiController
    {
        UnitOfWork unit = new UnitOfWork();

        [HttpGet]
        public HttpResponseMessage GetKyKT(DataSourceLoadOptions loadOptions)
        {
            var lstKyKT = unit.Query<tblKyKT>().ToList();
            return Request.CreateResponse(DataSourceLoader.Load(lstKyKT, loadOptions));
        }

        [HttpGet]
        public async Task<HttpResponseMessage> GetJSON(int id)
        {
            string url = $"https://api.scratch.mit.edu/projects/{id}";

            using (HttpClient client = new HttpClient())
            {
                try
                {
                    // Send GET request to the URL
                    HttpResponseMessage response = await client.GetAsync(url);

                    // Ensure the response status code is successful
                    response.EnsureSuccessStatusCode();

                    // Return the response directly
                    return response;
                }
                catch (HttpRequestException ex)
                {
                    // Handle errors (e.g., log or return custom error response)
                    return Request.CreateErrorResponse(System.Net.HttpStatusCode.BadRequest, ex.Message);
                }
            }
        }

        [HttpGet]
        public HttpResponseMessage GetHocSinh(DataSourceLoadOptions loadOptions)
        {
            List<HocSinhModel> lstHS = unit.Query<tblHocSinh>()
                                        .Select(x => new HocSinhModel
                                        {
                                            Id = x.Id,
                                            Lop = x.Lop,
                                            STTTrongLop = x.STTTrongLop,
                                            HoTen = x.HoTen,
                                            MaTruong = x.MaTruong.MaTruong,
                                            DoiMatKhau = x.DaDangNhap
                                        }).ToList();
            return Request.CreateResponse(DataSourceLoader.Load(lstHS, loadOptions));
        }

        [HttpGet]
        public HttpResponseMessage Fix()
        {
            //Thread thread = new Thread(() =>
            //{

            //});
            //for (int li = 199; li <= 270; li++)
            //{
            List<tblChiTietBangDiem> lstChiTiet = unit.Query<tblChiTietBangDiem>().Where(x => x.quizType == 2).ToList();//.OrderBy(x=>x.Id)//.Take(1000).Skip(li * 1000).ToList();
            string strSQL = "";
            //if (lstChiTiet.Count() == 0) 
            //    break;
            foreach (tblChiTietBangDiem chiTietBangDiem in lstChiTiet)
            {
                string da = "";
                if (chiTietBangDiem.quizType == 1)
                {
                    if (chiTietBangDiem.HoanThanh == true)
                    {
                        da = chiTietBangDiem.MaCauHoi.GetMemberValue(chiTietBangDiem.DapAnTrongCauHoi_bak).ToString();
                    }
                    else
                    {
                        da = chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi4").ToString();
                    }
                }
                else if (chiTietBangDiem.quizType == 2)
                {
                    if (chiTietBangDiem.HoanThanh == true)
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('╥');
                        foreach (string s in das)
                        {
                            da += '╥' + chiTietBangDiem.MaCauHoi.GetMemberValue(s).ToString();
                        }
                        //da = da.Left(da.Length - 1);
                    }
                    else
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('╥');
                        for (int i = das.Count() - 1; i >= 0; i--)
                            da += '╥' + chiTietBangDiem.MaCauHoi.GetMemberValue($"TraLoi{4 - i}").ToString();
                        //da = da.Left(da.Length - 1);
                    }

                }
                else if (chiTietBangDiem.quizType == 3)
                {
                    if (chiTietBangDiem.HoanThanh == true)
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('ß');
                        foreach (string s in das)
                        {
                            string[] ss = s.Split('╥');
                            da += chiTietBangDiem.MaCauHoi.GetMemberValue(ss[0]).ToString() + '╥' +
                                chiTietBangDiem.MaCauHoi.GetMemberValue(ss[1]).ToString() + 'ß';
                        }
                        da = da.Left(da.Length - 1);
                    }
                    else
                    {
                        da = chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi1") + "╥" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi5") + 'ß' +
                            chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi2") + "╥" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi7") + 'ß' +
                            chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi3") + "╥" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi6") + 'ß' +
                            chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi4") + "╥" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi8");
                    }
                }
                else if (chiTietBangDiem.quizType == 4)
                {
                    if (chiTietBangDiem.HoanThanh == true)
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('ß');
                        foreach (string s in das)
                        {
                            da += chiTietBangDiem.MaCauHoi.GetMemberValue(s).ToString() + 'ß';
                        }
                        da = da.Left(da.Length - 1);
                    }
                    else
                    {
                        da = chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi1") + "ß" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi3") + 'ß' +
                            chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi2") + "ß" + chiTietBangDiem.MaCauHoi.GetMemberValue("TraLoi4");
                    }
                }
                else if (chiTietBangDiem.quizType == 6)
                {
                    if (chiTietBangDiem.HoanThanh == true)
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('ß');
                        foreach (string s in das)
                        {
                            da += chiTietBangDiem.MaCauHoi.GetMemberValue(s).ToString() + 'ß';
                        }
                        da = da.Left(da.Length - 1);
                    }
                    else
                    {
                        string[] das = chiTietBangDiem.DapAnTrongCauHoi_bak.Split('ß');
                        for (int i = das.Count() - 1; i >= 0; i--)
                            da += chiTietBangDiem.MaCauHoi.GetMemberValue($"TraLoi{4 - i}") + "ß";
                        da = da.Left(da.Length - 1);
                    }
                }
                //chiTietBangDiem.DapAnHocSinhChon = da;
                //chiTietBangDiem.Save();
                strSQL += $"Update tblChiTietBangDiem set DapAnHocSinhChon=N'{da}' where Id={chiTietBangDiem.Id};";
            }
            unit.ExecuteNonQuery(strSQL);
            return Request.CreateResponse(HttpStatusCode.OK);
        }
    }
}