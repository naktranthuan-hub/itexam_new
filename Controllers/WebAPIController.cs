using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using TracNghiemHocSinh.Models;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using DevExpress.Xpo;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Controllers {
    [Route("api/WebAPI/{action}", Name = "WebAPI")]
    public class WebAPIController : ApiController {
        UnitOfWork unit = new UnitOfWork();

        [HttpGet]
        public HttpResponseMessage GetKyKT(DataSourceLoadOptions loadOptions)
        {
            var lstKyKT = unit.Query<tblKyKT>().ToList();
            return Request.CreateResponse(DataSourceLoader.Load(lstKyKT, loadOptions));
        }

        [HttpGet]
        public HttpResponseMessage GetHocSinh(DataSourceLoadOptions loadOptions)
        {
            List<HocSinhModel> lstHS = unit.Query<tblHocSinh>()
                                        .Select(x => new HocSinhModel
                                        {
                                            Id =x.Id,
                                            Lop=x.Lop,
                                            STTTrongLop= x.STTTrongLop,
                                            HoTen= x.HoTen,
                                            MaTruong= x.MaTruong.MaTruong,
                                            DoiMatKhau= x.DaDangNhap
                                        }).ToList();
            return Request.CreateResponse(DataSourceLoader.Load(lstHS, loadOptions));
        }
    }
}